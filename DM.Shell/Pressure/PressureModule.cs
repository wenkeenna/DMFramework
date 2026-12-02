using DM.Engine.Hosting;
using DM.InstrumentLib.Core;
using DM.InstrumentLib.Instruments.PressureSensor;
using Prism.Ioc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Shell.Pressure
{
    /// <summary>
    /// Shell 级模块：压力监控随程序启动，不依赖客户 Pack。
    /// 注意：必须排在 EngineModule 之后（AttachQueue 由 Engine 注册）。
    /// </summary>
    public sealed class PressureModule : ModuleBase
    {
        protected override void Register(IContainerRegistry r)
        {
            r.RegisterSingleton<PressureMonitorService>();
            r.RegisterSingleton<IPressureMonitor>(c => c.Resolve<PressureMonitorService>());
            r.RegisterSingleton<PressureStatusViewModel>();
            r.RegisterSingleton<PressureDefaultsSeeder>();
        }

        protected override void Attach(ModuleScope s)
        {
            // 登记为设备：启动后由 DeviceHub 后台自动连接
            s.Device<PressureMonitorService>();

            // 新项目/旧项目补齐压力参数（只补缺失）
            s.Seeder<PressureDefaultsSeeder>();
        }
    }
}
