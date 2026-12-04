using DM.Core.Common;
using DM.Core.Data;
using DM.InstrumentLib.Core;
using DM.InstrumentLib.Instruments.Dc65;
using DM.InstrumentLib.Instruments.Keithley2400;
using DM.InstrumentLib.Instruments.Tcm1031;
using DM.InstrumentLib.Instruments.UvLamp;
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
        public IDc65LampService Dc65 { get; }
        public ITcm1031Service Tcm { get; }
        public IUvLampService UvLamp { get; }

        public XInstruments(IDataContainer data)
        {
            SmuA = new Keithley2400Service("SMU_A", Port(data, "Instrument.SMU_A.Port", "COM4:9600"));
            SmuB = new Keithley2400Service("SMU_B", Port(data, "Instrument.SMU_B.Port", "COM5:9600"));

            Dc65 = new Dc65Service("DC65", Port(data, "Instrument.DC65.Port", "COM8"), 4);
            Tcm = new Tcm1031Service("TCM", Port(data, "Instrument.TCM.Port", "COM6"));
            UvLamp = new UvLampService("UV", Port(data, "Instrument.UV.Port", "COM7"), 4);
        }

        public IEnumerable<IInstrumentService> All
        {
            get
            {
                yield return SmuA;
                yield return SmuB;
                yield return Dc65;
                yield return Tcm;
                yield return UvLamp;
            }
        }

        private static string Port(IDataContainer data, string key, string fallback)
        {
            string v;
            return data != null && data.TryGet<string>(key, out v) && !string.IsNullOrWhiteSpace(v)
                ? v.Trim()
                : fallback;
        }
    }
}
