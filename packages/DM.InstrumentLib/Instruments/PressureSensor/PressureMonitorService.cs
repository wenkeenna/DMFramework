using DM.Core.Common;
using DM.Core.Data;
using DM.Core.Devices;
using DM.Core.Events;
using DM.Core.Logging;
using DM.InstrumentLib.Core;
using Prism.Events;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.PressureSensor
{
    /// <summary>
    /// 压力监控服务：作为"设备"由 DeviceHub 统一连接/断开。
    /// 轮询驱动 → 更新 Current → 超阈值发急停事件。
    /// </summary>
    /// <summary>
    /// 压力监控服务。
    /// 参数来源优先级：IDataContainer（根节点 Pressure） &gt; machine.json 的 Pressure 段 &gt; 内置默认。
    /// 注意：设备先连接、项目后打开，所以参数在 Loaded/Changed 时重新读取。
    /// </summary>
    public sealed class PressureMonitorService : BindableBase, IPressureMonitor, IDeviceSession, IDisposable
    {
        public const string DeviceName = "Pressure";

        /// <summary>参数根节点（和参数编辑器里的一致）。</summary>
        public const string RootKey = "Pressure";

        // 子键名兼容中英文，按顺序找第一个存在的
        private static readonly string[] KeysThreshold = { "报警阈值", "阈值", "Threshold", "AlarmThreshold" };
        private static readonly string[] KeysPollMs = { "采样周期", "周期", "PollMs", "Interval" };
        private static readonly string[] KeysMode = { "模式", "Mode" };

        private readonly PressureSensorDriver _driver;
        private readonly PressureOptions _opt;
        private readonly IDataContainer _data;
        private readonly IEventAggregator _events;
        private readonly IAppLogger _log;

        private CancellationTokenSource _loopCts;
        private Task _loopTask;

        private volatile bool _settingsDirty = true;   // 参数需要重读
        private int _pollMs;

        private PressureSnapshot _current = new PressureSnapshot();
        private double _threshold;
        private bool _isConnected;
        private bool _isAlarmActive;

        public PressureMonitorService(
            IMachineConfig machine,
            IDataContainer data,
            IEventAggregator events,
            IAppLogger log)
        {
            _opt = machine.Get<PressureOptions>("Pressure") ?? new PressureOptions();
            _driver = new PressureSensorDriver(_opt, events);
            _data = data;
            _events = events;
            _log = log;

            _threshold = _opt.Threshold > 0 ? _opt.Threshold : 0.5;
            _pollMs = _opt.PollMs > 0 ? _opt.PollMs : 100;

            // ★ 关键：项目打开 / 参数修改后重新读
            _data.Loaded += (s, e) => _settingsDirty = true;
            _data.Changed += (s, e) =>
            {
                if (e.Key != null &&
                    e.Key.StartsWith(RootKey + ".", StringComparison.OrdinalIgnoreCase))
                    _settingsDirty = true;
            };
        }

        // ───── IDeviceSession ─────
        public string Name => DeviceName;

        public PressureSnapshot Current
        {
            get => _current;
            private set => SetProperty(ref _current, value);
        }

        public bool IsConnected
        {
            get => _isConnected;
            private set => SetProperty(ref _isConnected, value);
        }

        public bool IsAlarmActive
        {
            get => _isAlarmActive;
            private set => SetProperty(ref _isAlarmActive, value);
        }

        public double Threshold
        {
            get => _threshold;
            private set => SetProperty(ref _threshold, value);
        }

        async Task IDeviceSession.ConnectAsync(CancellationToken ct)
        {
            // 先按 machine.json 初始化一次（项目还没开，容器里可能没值）
            ApplySettings();

            bool ok = await Task.Run(() => _driver.Open(), ct);
            if (!ok) throw new InvalidOperationException("压力采集卡打开失败（Mode=" + _opt.Mode + "）");

            IsConnected = true;
            StartLoop(ct);
        }

        async Task IDeviceSession.DisconnectAsync()
        {
            await StopLoopAsync();
           await _driver.CloseAsync();
            IsConnected = false;
        }

        public void Dispose()
        {
            try { _loopCts?.Cancel(); } catch (Exception) { }
            try { _loopCts?.Dispose(); } catch (Exception) { }
            _driver.Dispose();
        }

        // ───── 采集循环 ─────
        private void StartLoop(CancellationToken ct)
        {
            _loopCts?.Cancel();
            _loopCts?.Dispose();
            _loopCts = CancellationTokenSource.CreateLinkedTokenSource(ct);

            _loopTask = Task.Run(async () =>
            {
                int failCount = 0;

                while (!_loopCts.Token.IsCancellationRequested)
                {
                    // 参数变了（项目刚打开 / 操作员改了阈值）→ 立刻生效
                    if (_settingsDirty) ApplySettings();

                    try
                    {
                        if (_driver.TryRead(out PressureSnapshot snapshot))
                        {
                            if (!IsConnected)
                            {
                                IsConnected = true;
                                Log(LogLevel.Info, "压力采集恢复通讯。");
                            }

                            failCount = 0;
                            Current = snapshot;
                            EvaluateAlarm(snapshot);
                        }
                        else if (++failCount == 1 || failCount % 100 == 0)
                        {
                            IsConnected = false;
                            Log(LogLevel.Warn, "压力采集失败（第 " + failCount + " 次）。");
                        }
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex) { Log(LogLevel.Error, "压力采集异常：" + ex.Message); }

                    try { await Task.Delay(_pollMs, _loopCts.Token); }
                    catch (OperationCanceledException) { break; }
                }
            }, _loopCts.Token);
        }

        private async Task StopLoopAsync()
        {
            if (_loopCts == null) return;

            _loopCts.Cancel();

            if (_loopTask != null)
            {
                try { await _loopTask; }
                catch (OperationCanceledException) { }
                catch (Exception ex) { _log.Warn("压力采集循环退出异常：" + ex.Message); }
            }

            _loopCts.Dispose();
            _loopCts = null;
            _loopTask = null;
        }

        // ───── 参数读取 ─────
        private void ApplySettings()
        {
            _settingsDirty = false;

            double threshold = ReadDouble(KeysThreshold, _opt.Threshold > 0 ? _opt.Threshold : 0.5);
            if (threshold > 0 && threshold != Threshold)
            {
                Threshold = threshold;
                Log(LogLevel.Info, "压力报警阈值更新为 " + threshold.ToString("F4"));
            }

            double poll = ReadDouble(KeysPollMs, _opt.PollMs > 0 ? _opt.PollMs : 100);
            if (poll >= 10 && (int)poll != _pollMs)
            {
                _pollMs = (int)poll;
                Log(LogLevel.Info, "压力采样周期更新为 " + _pollMs + "ms");
            }
        }

        /// <summary>依次尝试多个子键名，取第一个存在的；都没有就返回 fallback。</summary>
        private double ReadDouble(string[] children, double fallback)
        {
            if (_data == null) return fallback;

            foreach (string child in children)
            {
                double v;
                if (_data.TryGet<double>(RootKey + "." + child, out v))
                    return v;
            }
            return fallback;
        }

        // ───── 报警 ─────
        private void EvaluateAlarm(PressureSnapshot s)
        {
            double t = Threshold;

            bool overByAvg =
                Math.Abs(s.LeftX) >= t || Math.Abs(s.LeftY) >= t || Math.Abs(s.LeftZ) >= t ||
                Math.Abs(s.RightX) >= t || Math.Abs(s.RightY) >= t || Math.Abs(s.RightZ) >= t;

            // ★ 平均值没超，但窗口内出现过冲击 → 也算超限
            bool overByPeak = s.PeakAbs >= t;

            bool over = overByAvg || overByPeak;

            if (over && !IsAlarmActive)
            {
                IsAlarmActive = true;

                Log(LogLevel.Error,
                    "压力报警（" + (overByPeak && !overByAvg ? "峰值" : "均值") + "）："
                    + Describe(s) + " 峰值=" + s.PeakAbs.ToString("F4")
                    + "（阈值 " + t.ToString("F4") + "）");

                try
                {
                    _events.GetEvent<EmergencyStopEvent>().Publish(new EmergencyStopMessage
                    {
                        IsActive = true,
                        Reason = "压力报警触发急停"
                    });
                }
                catch (Exception ex) { _log.Error("发布压力急停事件失败", ex); }
            }
            else if (!over && IsAlarmActive)
            {
                IsAlarmActive = false;
                Log(LogLevel.Info, "压力恢复正常：" + Describe(s));
            }
        }

        private static string Describe(PressureSnapshot s)
        {
            return "Lx=" + s.LeftX.ToString("F4") + ", Ly=" + s.LeftY.ToString("F4") + ", Lz=" + s.LeftZ.ToString("F4") +
                   ", Rx=" + s.RightX.ToString("F4") + ", Ry=" + s.RightY.ToString("F4") + ", Rz=" + s.RightZ.ToString("F4");
        }

        private void Log(LogLevel level, string message)
        {
            try
            {
                _events.GetEvent<AppLogEvent>().Publish(new LogEventMessage
                {
                    Level = level,
                    Title = "Pressure",
                    Message = message,
                    TimestampUtc = DateTime.UtcNow
                });
            }
            catch (Exception) { }
        }
    }
}
