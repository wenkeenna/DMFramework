using DM.InstrumentLib.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.PressureSensor
{
    /// <summary>
    /// 压电/应变式压力采集驱动。
    /// 目前 SIM 模式可跑；接真卡时把 AD8622 的调用填进 ReadCore。
    /// </summary>
    public sealed class PressureSensorDriver : IDisposable
    {
        private readonly PressureOptions _opt;
        private readonly Random _rnd = new Random(20251202);
        private double _phase;
        private bool _opened;
        private bool _simulation;

        public PressureSensorDriver(PressureOptions options)
        {
            _opt = options ?? new PressureOptions();
        }

        public bool IsOpen => _opened;

        public bool Open()
        {
            if (_opened) return true;

            _simulation = string.Equals(_opt.Mode, "SIM", StringComparison.OrdinalIgnoreCase);

            if (_simulation)
            {
                _opened = true;
                return true;
            }

            // ───── 真卡 AD8622 ─────
            // 1) 把 E:\DM.Framework\DM.Framework.Instrument\SDK\PCIE8622_64.cs
            //    和 Protocols\Ad8622\Ad8622Client.cs 复制到本项目
            // 2) 在这里 new Ad8622Client(...) 并 Init(...)
            // 3) ReadCore 里改成读取 client 的 LeftX..GlueZ
            throw new NotSupportedException(
                "压力采集卡模式尚未接入（Mode=" + _opt.Mode + "）。请先移植 Ad8622Client，或把 machine.json 的 Pressure.Mode 改成 \"SIM\"。");
        }

        public void Close()
        {
            _opened = false;
        }

        /// <summary>读取一次快照。失败返回 false（不抛）。</summary>
        public bool TryRead(out PressureSnapshot snapshot)
        {
            snapshot = null;
            if (!_opened) return false;

            try
            {
                snapshot = ReadCore();
                return snapshot != null;
            }
            catch (Exception)
            {
                return false;
            }
        }

        private PressureSnapshot ReadCore()
        {
            if (_simulation)
            {
                // 慢速正弦 + 小噪声，方便在状态栏/曲线上看到变化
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
                    LastUpdatedLocal = DateTime.Now
                };
            }

            // 真卡：接 Ad8622Client 后在这里返回真实值
            return null;
        }

        public void Dispose()
        {
            Close();
        }
    }
}
