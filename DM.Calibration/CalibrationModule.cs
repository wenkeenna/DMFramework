using DM.Core.Vision;
using DM.Engine.Hosting;
using Prism.Ioc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Calibration
{
    public sealed class CalibrationModule : ModuleBase
    {
        protected override void Register(IContainerRegistry r)
        {
            // 标定服务（含矩阵缓存，托盘取点高频调用不会反复读盘）
            r.RegisterSingleton<INinePointCalibrationService, NinePointCalibrationService>();

            // 有 IVisionSolution就用它，否则退化成空实现
            r.RegisterSingleton<ICalibrationVision>(c =>
            {
                try { return new VisionCalibrationSource(c.Resolve<IVisionSolution>()); }
                catch (Exception) { return new NullCalibrationVision(); }
            });

            r.RegisterDialog<CalibrationView, CalibrationViewModel>("CalibrationView");
        }

        protected override void Attach(ModuleScope s) { }
    }
}
