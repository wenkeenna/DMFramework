using Customer.X.Pack.Instruments;
using DM.Core.Devices;
using DM.Engine.Hosting;
using DM.InstrumentLib.Core;
using DM.InstrumentLib.Instruments.Keithley2400;
using DM.Scripting.Commands;
using DM.TrayMap.Models;
using DM.TrayMap.Services;
using Prism.Ioc;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack
{
    public sealed class CustomerXPackModule : ModuleBase
    {
        protected override void Register(IContainerRegistry r)
        {
            r.RegisterSingleton<SetPmCommand>(); r.RegisterSingleton<ReadPmCommand>();
            r.RegisterSingleton<ReadPowerTaskType>();
            r.RegisterForNavigation<ReadPowerEditorView, ReadPowerEditorViewModel>("ReadPowerEditorView");

        
        }

        protected override void Attach(ModuleScope s)
        { 
            s.TaskType<ReadPowerTaskType>().Command<SetPmCommand>().Command<ReadPmCommand>();

            var inst = s.Resolve<XInstruments>();
            var devices = s.Resolve<IDeviceHub>();
            var rm = s.Resolve<IRegionManager>();

            // 1) 两台源表登记到设备中心（启动后台自动连接）
            foreach (IInstrumentService svc in inst.All)
                devices.Register(svc);

            // 2) 每个区域放一个视图，DataContext 直接指向对应实例
            rm.RegisterViewWithRegion("SmuARegion", () => new Keithley2400View
            {
                DataContext = new Keithley2400ViewModel(inst.SmuA) { ResourceAddress = inst.SmuAAddress }
            });

            rm.RegisterViewWithRegion("SmuBRegion", () => new Keithley2400View
            {
                DataContext = new Keithley2400ViewModel(inst.SmuB) { ResourceAddress = inst.SmuBAddress }
            });


            var trays = s.Resolve<ITrayGridService>();

            if (trays.GetAllTrays().Count == 0)     // 只初始化一次，避免重启后重复添加
            {
                trays.AddTray(new TrayConfig
                {
                    Id = "TrayA",                    // 上料盘
                    Rows = 5,
                    Columns = 6,
                    CellWidth = 28,
                    CellHeight = 28,
                    OriginX = 0,
                    OriginY = 0
                });

                trays.AddTray(new TrayConfig
                {
                    Id = "TrayB",                    // 下料盘
                    Rows = 4,
                    Columns = 8,
                    CellWidth = 24,
                    CellHeight = 24,
                    OriginX = 0,                   // 机械坐标原点可以不同
                    OriginY = 0
                });

                trays.AddTray(new TrayConfig
                {
                    Id = "TrayC",                    // NG 盘
                    Rows = 3,
                    Columns = 3,
                    CellWidth = 24,
                    CellHeight = 24,
                    OriginX = 0,
                    OriginY = 0
                });
            }



            // 压力监控：登记为设备（启动后台自动连接）
            //var pressure = s.Resolve<DM.InstrumentLib.Instruments.PressureSensor.PressureMonitorService>();
            //devices.Register(pressure);


            //var statusVm = s.Resolve<DM.InstrumentLib.Instruments.PressureSensor.PressureStatusViewModel>();

            //rm.RegisterViewWithRegion("ShellStatusRegion", () => new DM.InstrumentLib.Instruments.PressureSensor.PressureStatusView
            //{
            //    DataContext = statusVm
            //});

            // 状态栏视图
            // rm.RegisterViewWithRegion("ShellStatusRegion", typeof(DM.InstrumentLib.Instruments.PressureSensor.PressureStatusView));

        }
    }
}
