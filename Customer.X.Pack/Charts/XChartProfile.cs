using DM.Core.Charts;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack.Charts
{
    public sealed class XChartProfile : IChartProfile
    {
        public IReadOnlyList<ChartDef> Charts { get; } = new[]
        {
        new ChartDef("scan1", "耦合曲线 1"),
        new ChartDef("scan2", "耦合曲线 2", maxPoints: 20000)
    };
    }
}
