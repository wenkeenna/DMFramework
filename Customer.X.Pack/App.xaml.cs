using Customer.X.Pack.Charts;
using Customer.X.Pack.DockLayout;
using Customer.X.Pack.Instruments;
using Customer.X.Pack.Motion;
using DM.Charts;
using DM.Core.Charts;
using DM.Core.Common;
using DM.Core.Shell;
using DM.Motion.Leadshine;
using DM.Motion.Models;
using DM.Motion.Module;
using DM.Motion.Sequence;
using DM.Process.Module;
using DM.Shell;
using DM.TrayMap.Modules;
using Prism.Ioc;
using Prism.Modularity;
using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.Linq;
using System.Threading.Tasks;
using System.Windows;

namespace Customer.X.Pack
{
    /// <summary>
    /// App.xaml 的交互逻辑
    /// </summary>
    public partial class App : DmApp
    {
        protected override string AppTitle => "X 客户设备控制系统";

        protected override void ConfigureCustomerModules(IModuleCatalog catalog)
        {
            catalog.AddModule<MotionModule>();
            catalog.AddModule<LeadshineMotionModule>();     // 雷赛驱动，待实现
            catalog.AddModule<ProcessModule>();
            catalog.AddModule<TrayMapModule>();

            catalog.AddModule<CustomerXPackModule>();

            catalog.AddModule<ChartsModule>();
        }

        /// <summary>所有落盘位置的根目录；其下 Config、Logs、Projects 自动创建。</summary>
        protected override AppPaths CreatePaths()
        {
            return new AppPaths(@"D:\DMData\CustomerX");
        }



        /// <summary>客户专有服务在这里注册（仪器、传感器等），接口由对应模块或 Pack 定义。</summary>
        protected override void RegisterCustomerTypes(IContainerRegistry r)
        {
            //r.RegisterSingleton<DM.Process.Services.IForceSource, MyPressureForceSource>();   // 力传感器（见第 3 部分）
            //r.RegisterSingleton<IPowerMeter, MyPowerMeter>();                                  // 功率计


            r.RegisterSingleton<IMotionProfile, XMotionProfile>();
            r.RegisterInstance(XLeadshine.Create());

            r.RegisterSingleton<DM.Motion.Manual.IManualLayout, XManualLayout>();

            r.RegisterSingleton<IDockLayoutProfile, XDockLayout>();

            r.RegisterSingleton<ISequenceProfile, XSequenceProfile>();

            r.RegisterSingleton<XInstruments>();

            // ───── 压力传感器 ─────
            //r.RegisterSingleton<DM.InstrumentLib.Instruments.PressureSensor.PressureMonitorService>();
            //r.RegisterSingleton<DM.InstrumentLib.Core.IPressureMonitor>(
            //    c => c.Resolve<DM.InstrumentLib.Instruments.PressureSensor.PressureMonitorService>());
            //r.RegisterSingleton<DM.InstrumentLib.Instruments.PressureSensor.PressureStatusViewModel>();

            r.RegisterSingleton<IChartProfile, XChartProfile>();

        }

     
    }
}
