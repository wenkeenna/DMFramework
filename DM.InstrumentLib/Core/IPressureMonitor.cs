using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Core
{
    /// <summary>压力六通道快照。</summary>
    public sealed class PressureSnapshot
    {
        public double LeftX { get; set; }
        public double LeftY { get; set; }
        public double LeftZ { get; set; }

        public double RightX { get; set; }
        public double RightY { get; set; }
        public double RightZ { get; set; }

        public double GlueZ { get; set; }

        public DateTime LastUpdatedLocal { get; set; }
    }

    /// <summary>machine.json 的 "Pressure" 段。</summary>
    public sealed class PressureOptions
    {
        /// <summary>"SIM"（仿真）或 "AD8622"（真卡）。</summary>
        public string Mode { get; set; } = "SIM";

        /// <summary>报警阈值（绝对值）。</summary>
        public double Threshold { get; set; } = 0.5;

        /// <summary>快照刷新周期（毫秒）。</summary>
        public int PollMs { get; set; } = 100;
    }

    /// <summary>压力监控契约：界面只依赖它，不依赖具体驱动。</summary>
    public interface IPressureMonitor : INotifyPropertyChanged
    {
        bool IsConnected { get; }
        bool IsAlarmActive { get; }
        double Threshold { get; }
        PressureSnapshot Current { get; }
    }
}
