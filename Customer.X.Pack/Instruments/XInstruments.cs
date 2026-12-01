using DM.Core.Common;
using DM.InstrumentLib.Core;
using DM.InstrumentLib.Instruments.Keithley2400;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack.Instruments
{
    /// <summary>
    /// 本项目装了哪些仪器，全部在这里决定。换项目只改这个文件。
    /// </summary>
    public sealed class XInstruments
    {
        public IKeithley2400Service SmuA { get; }
        public IKeithley2400Service SmuB { get; }

        public string SmuAAddress { get; }
        public string SmuBAddress { get; }

        public XInstruments(IMachineConfig machine)
        {
            SmuAAddress = Port(machine, "SMU_A", "COM4:9600");
            SmuBAddress = Port(machine, "SMU_B", "COM5:9600");

            // 每台一个实例，id 必须唯一（设备中心的键）
            SmuA = new Keithley2400Service("SMU_A", SmuAAddress);
            SmuB = new Keithley2400Service("SMU_B", SmuBAddress);
        }

        /// <summary>交给 DeviceHub 登记的全部设备。</summary>
        public IEnumerable<IInstrumentService> All
        {
            get { yield return SmuA; yield return SmuB; }
        }

        // ───── 读 machine.json 的端口配置 ─────
        private sealed class PortOptions { public string Port { get; set; } = ""; }

        private static string Port(IMachineConfig machine, string section, string fallback)
        {
            var o = machine.Get<PortOptions>(section);
            return string.IsNullOrWhiteSpace(o.Port) ? fallback : o.Port;
        }
    }
}
