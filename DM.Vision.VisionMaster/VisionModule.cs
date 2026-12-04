using DM.Core.Common;
using DM.Core.Vision;
using DM.Engine.Hosting;
using DM.Vision.VisionMaster.ViewModels;
using DM.Vision.VisionMaster.Views;
using Prism.Ioc;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Vision.VisionMaster
{
    public sealed class VisionModule : ModuleBase
    {
        protected override void Register(IContainerRegistry r)
        {
            r.RegisterSingleton<VisionMasterOptions>(c =>
            {
                 return new VisionMasterOptions();
            });

            r.RegisterSingleton<VisionMasterSolution>();
            r.RegisterSingleton<IVisionSolution>(c => c.Resolve<VisionMasterSolution>());

            r.RegisterSingleton<IVisionModuleHost>(c => c.Resolve<VisionMasterSolution>());
            // 视图 + VM
            r.RegisterSingleton<VisionRealTimeViewModel>();
            r.RegisterForNavigation<VisionRealTimeView, VisionRealTimeViewModel>("VisionRealTimeView");
            r.RegisterForNavigation<VisionProcessView, VisionProcessViewModel>("VisionProcessView");
            r.RegisterDialog<VisionEditView, VisionEditViewModel>("VisionEditView");
        }

        protected override void Attach(ModuleScope s)
        {
            s.Device<VisionMasterSolution>();     // 启动后自动 LoadAsync


            var rm = s.Resolve<IRegionManager>();
            rm.RegisterViewWithRegion("VisionRealtimeRegion", typeof(VisionRealTimeView));
            rm.RegisterViewWithRegion("VisionProcessRegion", typeof(VisionProcessView));
        }
    }
}
