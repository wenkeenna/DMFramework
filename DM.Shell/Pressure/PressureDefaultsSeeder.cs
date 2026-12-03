using DM.Core.Data;
using DM.Core.Projects;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Shell.Pressure
{
    /// <summary>补齐压力参数，幂等（新项目和打开旧项目都会调用）。</summary>
    public sealed class PressureDefaultsSeeder : IParameterSeeder
    {
        public void Seed(IDataContainer d)
        {
            if (!d.Contains("Pressure.报警阈值"))
                d.Set("Pressure.报警阈值", 0.5, DataScope.Machine);

            if (!d.Contains("Pressure.采样周期"))
                d.Set("Pressure.采样周期", 100, DataScope.Machine);

            if (!d.Contains("Pressure.采样周期"))
                d.Set("Pressure.采样周期", 100, DataScope.Machine);
        }
    }
}
