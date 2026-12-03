using DM.InstrumentLib.Core;
using DM.InstrumentLib.Instruments.PressureSensor.SDK;
using Prism.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.PressureSensor
{
    /// <summary>
    /// 压力采集驱动：
    /// - Mode = "SIM"    → 内置仿真（开发/无卡时用）
    /// - Mode = "AD8622" → 真实 PCIE8622 采集卡
    /// </summary>
    public sealed class PressureSensorDriver : IDisposable
    {
        private readonly PressureOptions _opt;
        private readonly IEventAggregator _events;
        private readonly Random _rnd = new Random(20251202);

        private Ad8622Client _client;
        private double _phase;
        private bool _opened;
        private bool _simulation;

        public PressureSensorDriver(PressureOptions options, IEventAggregator events)
        {
            _opt = options ?? new PressureOptions();
            _events = events;
        }

        public bool IsOpen => _opened;

        /// <summary>最近一次打开/读取失败的原因。</summary>
        public string LastError { get; private set; } = "";

        public bool Open()
        {
            if (_opened) return true;

            _simulation = string.Equals(_opt.Mode, "SIM", StringComparison.OrdinalIgnoreCase);

            if (_simulation)
            {
                _opened = true;
                return true;
            }

            try
            {
                _client = new Ad8622Client
                {
                    DeviceIndex = _opt.DeviceIndex,
                    AverageGroups = _opt.AverageGroups
                };

                if (!_client.Init(_events))
                {
                    LastError = _client.LastError;
                    _client.Dispose();
                    _client = null;
                    return false;
                }

                _opened = true;
                return true;
            }
            catch (Exception ex)
            {
                LastError = "打开采集卡异常：" + ex.Message;
                try { _client?.Dispose(); } catch (Exception) { }
                _client = null;
                return false;
            }
        }

        public async Task CloseAsync()
        {
            if (_client != null)
            {
                try { await _client.CloseAsync(); }
                catch (Exception ex) { LastError = "关闭采集卡异常：" + ex.Message; }

                try { _client.Dispose(); } catch (Exception) { }
                _client = null;
            }

            _opened = false;
        }

        /// <summary>读取一次快照。失败返回 false（不抛）。</summary>
        public bool TryRead(out PressureSnapshot snapshot)
        {
            snapshot = null;
            if (!_opened) return false;

            try
            {
                if (_simulation)
                {
                    snapshot = Simulate();
                    return snapshot != null;
                }

                if (_client == null || !_client.Status)
                {
                    LastError = _client == null ? "采集卡未初始化" : _client.LastError;
                    return false;
                }

                snapshot = new PressureSnapshot
                {
                    LeftX = _client.LeftX,
                    LeftY = _client.LeftY,
                    LeftZ = _client.LeftZ,

                    RightX = _client.RightX,
                    RightY = _client.RightY,
                    RightZ = _client.RightZ,

                    GlueZ = _client.GlueZ,

                    PeakAbs = _client.PeakAbs,
                    LastUpdatedLocal = DateTime.Now
                };

                return true;
            }
            catch (Exception ex)
            {
                LastError = "读取异常：" + ex.Message;
                return false;
            }
        }

        private PressureSnapshot Simulate()
        {
            _phase += 0.05;
            double a = Math.Sin(_phase) * 0.08 + (_rnd.NextDouble() - 0.5) * 0.004;

            return new PressureSnapshot
            {
                LeftX = a,
                LeftY = a * 0.8,
                LeftZ = a * 0.6,
                RightX = -a,
                RightY = -a * 0.8,
                RightZ = -a * 0.6,
                GlueZ = a * 0.3,
                PeakAbs = Math.Abs(a) * 1.05,
                LastUpdatedLocal = DateTime.Now
            };
        }

        public void Dispose()
        {
            try { _client?.Dispose(); } catch (Exception) { }
            _client = null;
            _opened = false;
        }
    }
}
