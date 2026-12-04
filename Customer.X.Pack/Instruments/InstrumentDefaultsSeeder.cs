using DM.Core.Data;
using DM.Core.Projects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack.Instruments
{
    /// <summary>仪表串口默认值。只补缺失，不覆盖用户改过的值。</summary>
    public sealed class InstrumentDefaultsSeeder : IParameterSeeder
    {
        public void Seed(IDataContainer d)
        {
            Seed(d, "Instrument.SMU_A.Port", "COM4:9600");
            Seed(d, "Instrument.SMU_B.Port", "COM5:9600");
            Seed(d, "Instrument.DC65.Port", "COM8");
            Seed(d, "Instrument.TCM.Port", "COM6");
            Seed(d, "Instrument.UV.Port", "COM7");
        }

        private static void Seed(IDataContainer d, string key, string value)
        {
            if (!d.Contains(key)) d.Set(key, value, DataScope.Machine);
        }
    }
}
