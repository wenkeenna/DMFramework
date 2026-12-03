using DM.Core.Charts;
using DM.Core.Logging;
using DM.Engine.Hosting;
using Prism.Ioc;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Charts
{
    public sealed class ChartsModule : ModuleBase
    {
        public static string RegionOf(string id) { return "ChartRegion_" + id; }

        protected override void Register(IContainerRegistry r)
        {
            r.RegisterSingleton<ChartRegistry>();
            r.RegisterSingleton<IChartRegistry>(c => c.Resolve<ChartRegistry>());
        }

        protected override void Attach(ModuleScope s)
        {
            var reg = s.Resolve<ChartRegistry>(); var log = s.Resolve<IAppLogger>(); var rm = s.Resolve<IRegionManager>();
            ChartHost.Registry = reg;

            IChartProfile profile = null;
            try { profile = s.Resolve<IChartProfile>(); } catch (Exception) { }
            if (profile == null) { log.Info("没有声明图表（IChartProfile），图表模块空闲。"); return; }

            foreach (ChartDef d in profile.Charts)
            {
                try
                {
                    reg.Declare(d);
                    string id = d.Id;
                    rm.RegisterViewWithRegion(RegionOf(id), () => new ChartView { ChartId = id });    // Dock 布局里可直接用区域
                }
                catch (Exception ex) { log.Error("声明图表失败：" + d.Id, ex); }
            }
        }
    }
}
