using DM.Core.Events;
using DM.Core.Logging;
using Prism.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.PressureSensor.SDK
{
    /// <summary>
    /// 阿尔泰 PCIE8622_64 模拟量采集卡（7 通道压力）。
    /// 内部线程持续采样：一次读 990 字 = 90 组 × 11 通道，
    /// 对多组求平均降噪，同时记录窗口极值用于捕捉瞬时冲击。
    /// </summary>
    public sealed class Ad8622Client : IDisposable
    {
        private const int LoopMinIntervalMs = 1;
        private const int FailureRetryDelayMs = 50;

        private readonly ADChannelConfig _config;
        private readonly object _ioLock = new object();
        private readonly int[] _adBuffer = new int[1200];

        private PCIE8622_64.PCIE8622_PARA_AD _adPara;
        private IntPtr _hDevice = IntPtr.Zero;
        private int _readSizeWords;
        private int _channelCount;
        private int _inputRange;

        private CancellationTokenSource _loopCts;
        private Task _loopTask;
        private IEventAggregator _eventAggregator;

        // 零点（V）
        private double _zeroLX, _zeroLY, _zeroLZ;
        private double _zeroRX, _zeroRY, _zeroRZ;
        private double _zeroGlue;

        public Ad8622Client(ADChannelConfig config = null)
        {
            _config = config ?? new ADChannelConfig();
        }

        public bool Status { get; private set; }
        public string LastError { get; private set; } = "";

   

     

        public float LeftX { get; private set; }
        public float LeftY { get; private set; }
        public float LeftZ { get; private set; }

        public float RightX { get; private set; }
        public float RightY { get; private set; }
        public float RightZ { get; private set; }

        public float GlueZ { get; private set; }

        public int DeviceIndex { get; set; } = 0;

        public int InputRange
        {
            get { return _inputRange; }
            set { _inputRange = value; }
        }

        /// <summary>参与平均的组数；0 或大于实际 = 用满本次读到的全部组（默认 90）。</summary>
        public int AverageGroups { get; set; } = 0;

        /// <summary>
        /// 最近一个窗口内，6 个监测通道相对零点的最大偏差（已去零点、取绝对值）。
        /// 平均值防误报，这个值防漏报（瞬时冲击）。
        /// </summary>
        public double PeakAbs { get; private set; }


        // ───────────────────────── 初始化 ─────────────────────────

        public bool Init(IEventAggregator eventAggregator)
        {
            _eventAggregator = eventAggregator;

            lock (_ioLock)
            {
                if (_hDevice != IntPtr.Zero) ReleaseDevice();

                try
                {
                    _hDevice = PCIE8622_64.PCIE8622_CreateDevice(DeviceIndex);
                    if (_hDevice == (IntPtr)(-1))
                    {
                        _hDevice = IntPtr.Zero;
                        return Fail("创建采集卡失败（DeviceIndex=" + DeviceIndex + "）");
                    }

                    _adPara = new PCIE8622_64.PCIE8622_PARA_AD();
                    _adPara.ADMode = PCIE8622_64.PCIE8622_ADMODE_SEQUENCE;
                    _adPara.FirstChannel = 0;
                    _adPara.LastChannel = 10;
                    _adPara.Frequency = 100000;
                    _adPara.InputRange = InputRange;
                    _adPara.GroundingMode = PCIE8622_64.PCIE8622_GNDMODE_SE;
                    _adPara.GroupInterval = 50;
                    _adPara.LoopsOfGroup = 1;
                    _adPara.Gains = PCIE8622_64.PCIE8622_GAINS_1MULT;
                    _adPara.TriggerMode = PCIE8622_64.PCIE8622_TRIGMODE_SOFT;
                    _adPara.TriggerSource = PCIE8622_64.PCIE8622_TRIGSRC_ATR;
                    _adPara.TriggerType = PCIE8622_64.PCIE8622_TRIGTYPE_EDGE;
                    _adPara.TrigLevelVolt = 0;
                    _adPara.TriggerDir = PCIE8622_64.PCIE8622_TRIGDIR_NEGATIVE;
                    _adPara.ClockSource = PCIE8622_64.PCIE8622_CLOCKSRC_IN;
                    _adPara.bClockOutput = PCIE8622_64.PCIE8622_CLOCKOUT_DISABLE;

                    _channelCount = _adPara.LastChannel - _adPara.FirstChannel + 1;
                    _readSizeWords = 1000 - 1000 % _channelCount;

                    if (!PCIE8622_64.PCIE8622_InitDeviceProAD(_hDevice, ref _adPara))
                    {
                        ReleaseDevice();
                        return Fail("初始化采集卡失败（InitDeviceProAD）");
                    }

                    if (!PCIE8622_64.PCIE8622_StartDeviceProAD(_hDevice))
                    {
                        ReleaseDevice();
                        return Fail("启动采集卡失败（StartDeviceProAD）");
                    }

                    CalibrateZero();

                    Status = true;
                    _loopCts = new CancellationTokenSource();
                    _loopTask = Task.Run(() => AcquisitionLoop(_loopCts.Token));

                    return true;
                }
                catch (Exception ex)
                {
                    ReleaseDevice();
                    return Fail("初始化异常：" + ex.Message);
                }
            }
        }

        public void RecalibrateZero()
        {
            try { CalibrateZero(); }
            catch (Exception ex) { Fail("零点校准失败：" + ex.Message); }
        }

        // ───────────────────────── 采集循环 ─────────────────────────

        private void AcquisitionLoop(CancellationToken ct)
        {
            var avg = new float[16];
            var lo = new float[16];
            var hi = new float[16];
            int failures = 0;

            while (!ct.IsCancellationRequested)
            {
                try
                {
                    if (ReadVolts(avg, lo, hi))
                    {
                        Status = true;
                        failures = 0;

                        // 平均值 → 显示 / 趋势
                        LeftX = (float)(avg[_config.LeftX] - _zeroLX);
                        LeftY = (float)(avg[_config.LeftY] - _zeroLY);
                        LeftZ = (float)(avg[_config.LeftZ] - _zeroLZ);

                        RightX = (float)(avg[_config.RightX] - _zeroRX);
                        RightY = (float)(avg[_config.RightY] - _zeroRY);
                        RightZ = (float)(avg[_config.RightZ] - _zeroRZ);

                        GlueZ = (float)(avg[_config.GlueZ] - _zeroGlue);

                        // 窗口极值 → 报警用（防漏掉瞬时冲击）
                        PeakAbs = Math.Max(
                            Dev(hi, lo, _config.LeftX, _zeroLX),
                            Math.Max(
                                Dev(hi, lo, _config.LeftY, _zeroLY),
                                Math.Max(
                                    Dev(hi, lo, _config.LeftZ, _zeroLZ),
                                    Math.Max(
                                        Dev(hi, lo, _config.RightX, _zeroRX),
                                        Math.Max(
                                            Dev(hi, lo, _config.RightY, _zeroRY),
                                            Dev(hi, lo, _config.RightZ, _zeroRZ))))));
                    }
                    else
                    {
                        Status = false;

                        if (++failures == 1 || failures % 100 == 0)
                            Fail("读取失败（第 " + failures + " 次）：" + LastError);

                        Thread.Sleep(FailureRetryDelayMs);
                        continue;
                    }
                }
                catch (Exception ex)
                {
                    Status = false;
                    Fail("采集异常：" + ex.Message);
                    Thread.Sleep(FailureRetryDelayMs);
                    continue;
                }

                //Thread.Sleep(ReadLoopMinIntervalMs);
            }

            Status = false;
        }

        private static double Dev(float[] hi, float[] lo, int ch, double zero)
        {
            return Math.Max(Math.Abs(hi[ch] - zero), Math.Abs(lo[ch] - zero));
        }

        // ───────────────────────── 读取（多组平均 + 极值）─────────────────────────

        /// <summary>
        /// 读一次：avg 为各通道平均值(V)，lo/hi 为窗口内最小/最大(V)。
        /// 一次读 990 字 = 90 组 × 11 通道，全部参与平均。
        /// </summary>
        private bool ReadVolts(float[] avg, float[] lo, float[] hi)
        {
            if (avg == null || lo == null || hi == null ||
                avg.Length < _channelCount || lo.Length < _channelCount || hi.Length < _channelCount)
            {
                LastError = "缓冲区太小，至少需要 " + _channelCount + " 个元素";
                return false;
            }

            lock (_ioLock)
            {
                if (_hDevice == IntPtr.Zero) { LastError = "设备未初始化"; return false; }

                int retWords = 0;
                if (!PCIE8622_64.PCIE8622_ReadDeviceProAD_Npt(_hDevice, _adBuffer, _readSizeWords, ref retWords))
                {
                    LastError = "ReadDeviceProAD_Npt 返回失败";
                    return false;
                }

                if (retWords < _channelCount)
                {
                    LastError = "读取字数不足：" + retWords + " < " + _channelCount;
                    return false;
                }

                // ★ 本次读到的完整组数（990 / 11 = 90）
                int groups = retWords / _channelCount;
                int useGroups = (AverageGroups > 0 && AverageGroups < groups) ? AverageGroups : groups;

                for (int i = 0; i < _channelCount; i++)
                {
                    double sum = 0;
                    double minV = double.MaxValue;
                    double maxV = double.MinValue;

                    for (int g = 0; g < useGroups; g++)
                    {
                        uint raw = (uint)_adBuffer[g * _channelCount + i] & 0xFFFF;

                        double mv;
                        switch (InputRange)
                        {
                            case PCIE8622_64.PCIE8622_INPUT_N10000_P10000mV: mv = (20000.0 / 65536) * raw - 10000.0; break;
                            case PCIE8622_64.PCIE8622_INPUT_N5000_P5000mV: mv = (10000.0 / 65536) * raw - 5000.0; break;
                            case PCIE8622_64.PCIE8622_INPUT_N2500_P2500mV: mv = (5000.0 / 65536) * raw - 2500.0; break;
                            case PCIE8622_64.PCIE8622_INPUT_0_P10000mV: mv = (10000.0 / 65536) * raw; break;
                            case PCIE8622_64.PCIE8622_INPUT_0_P5000mV: mv = (5000.0 / 65536) * raw; break;
                            default:
                                LastError = "未支持的输入量程：" + InputRange;
                                return false;
                        }

                        sum += mv;
                        if (mv < minV) minV = mv;
                        if (mv > maxV) maxV = mv;
                    }

                    avg[i] = (float)(sum / useGroups / 1000.0);
                    lo[i] = (float)(minV / 1000.0);
                    hi[i] = (float)(maxV / 1000.0);
                }

                return true;
            }
        }

        private bool TryRawToMillivolts(uint raw, out double mv)
        {
            switch (InputRange)
            {
                case PCIE8622_64.PCIE8622_INPUT_N10000_P10000mV: mv = (20000.0 / 65536) * raw - 10000.0; return true;
                case PCIE8622_64.PCIE8622_INPUT_N5000_P5000mV: mv = (10000.0 / 65536) * raw - 5000.0; return true;
                case PCIE8622_64.PCIE8622_INPUT_N2500_P2500mV: mv = (5000.0 / 65536) * raw - 2500.0; return true;
                case PCIE8622_64.PCIE8622_INPUT_0_P10000mV: mv = (10000.0 / 65536) * raw; return true;
                case PCIE8622_64.PCIE8622_INPUT_0_P5000mV: mv = (5000.0 / 65536) * raw; return true;
                default:
                    mv = 0;
                    return false;
            }
        }

        private void CalibrateZero()
        {
            var avg = new float[16];
            var lo = new float[16];
            var hi = new float[16];
            var samples = new List<float[]>();

            for (int i = 0; i < 10; i++)
            {
                if (ReadVolts(avg, lo, hi)) samples.Add((float[])avg.Clone());
                Thread.Sleep(10);
            }

            if (samples.Count == 0)
            {
                LastError = "零点校准失败：没有采到有效数据";
                return;
            }

            _zeroLX = Avg(samples, _config.LeftX);
            _zeroLY = Avg(samples, _config.LeftY);
            _zeroLZ = Avg(samples, _config.LeftZ);

            _zeroRX = Avg(samples, _config.RightX);
            _zeroRY = Avg(samples, _config.RightY);
            _zeroRZ = Avg(samples, _config.RightZ);

            _zeroGlue = Avg(samples, _config.GlueZ);
        }

        private static double Avg(List<float[]> samples, int channel)
        {
            double sum = 0;
            foreach (var s in samples) sum += s[channel];
            return sum / samples.Count;
        }

        // ───────────────────────── 关闭 ─────────────────────────

        public async Task CloseAsync()
        {
            CancellationTokenSource cts = _loopCts;
            _loopCts = null;

            if (cts != null)
            {
                try { cts.Cancel(); } catch (Exception) { }

                Task loop = _loopTask;
                _loopTask = null;

                if (loop != null)
                {
                    try { await loop; }
                    catch (OperationCanceledException) { }
                    catch (Exception ex) { Fail("采集循环退出异常：" + ex.Message); }
                }

                cts.Dispose();
            }

            lock (_ioLock) ReleaseDevice();
        }

        public void Dispose()
        {
            try { _loopCts?.Cancel(); } catch (Exception) { }
            try { _loopTask?.Wait(500); } catch (Exception) { }
            try { _loopCts?.Dispose(); } catch (Exception) { }
            _loopCts = null;
            _loopTask = null;

            lock (_ioLock) ReleaseDevice();
        }

        private void ReleaseDevice()
        {
            if (_hDevice == IntPtr.Zero) return;

            try
            {
                PCIE8622_64.PCIE8622_ReleaseDeviceProAD(_hDevice);
                PCIE8622_64.PCIE8622_ReleaseDevice(_hDevice);
            }
            catch (Exception ex)
            {
                LastError = "释放设备失败：" + ex.Message;
            }
            finally
            {
                _hDevice = IntPtr.Zero;
                Status = false;
            }
        }

        private bool Fail(string message)
        {
            LastError = message;
            return false;
        }

        // ───────────────────────── 通道配置 ─────────────────────────

        public sealed class ADChannelConfig
        {
            public int LeftX { get; set; } = 5;
            public int LeftY { get; set; } = 4;
            public int LeftZ { get; set; } = 3;

            public int RightX { get; set; } = 2;
            public int RightY { get; set; } = 1;
            public int RightZ { get; set; } = 0;

            public int GlueZ { get; set; } = 6;
        }
    }
}
