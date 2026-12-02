using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Core
{
    /// <summary>machine.json 里每一台仪器的配置（按实例 id 区分）。</summary>
    public sealed class InstrumentOptions
    {
        /// <summary>型号："Keithley2400" / "KeysightB2900"。</summary>
        public string Model { get; set; } = "";

        /// <summary>资源地址：串口 "COM4:9600"、或 "SIM"（仿真）。</summary>
        public string Resource { get; set; } = "";

        /// <summary>本机是否装这台仪器。</summary>
        public bool Enabled { get; set; } = true;

        /// <summary>轮询间隔（毫秒），0 表示不自动轮询。</summary>
        public int PollMs { get; set; } = 200;

        /// <summary>连接成功后是否自动开始采集。</summary>
        public bool AutoStartPolling { get; set; } = true;
    }

    /// <summary>machine.json 的 "Instruments" 段。</summary>
    public sealed class InstrumentConfig
    {
        public Dictionary<string, InstrumentOptions> Items { get; set; }
            = new Dictionary<string, InstrumentOptions>(StringComparer.OrdinalIgnoreCase);
    }
}
