using DM.Charts;
using DM.Core.Shell;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack.DockLayout
{
    public sealed class XDockLayout : IDockLayoutProfile
    {
        public string Name => "XDispenser";
        public IReadOnlyList<DockPanelSpec> Panels { get; } = new[]
        {
            new DockPanelSpec { Id = "tasks",  Title = "任务列表", Region = "TaskListRegion",     Side = DockSide.Left,   Size = 440, CanClose = false },

        

            new DockPanelSpec { Id = "manual", Title = "手动",     Region = "ManualMotionRegion", Side = DockSide.Right,  Size = 520, Order = 1 },

            new DockPanelSpec { Id = "smu_a",  Title = "源表 A",  Region = "SmuARegion",        Side = DockSide.Right,  Size = 460, Order = 1 },
            new DockPanelSpec { Id = "smu_b",  Title = "源表 B",  Region = "SmuBRegion",        Side = DockSide.Right,  Size = 460, Order = 2 },

            new DockPanelSpec { Id = "log",    Title = "日志",     Region = "LogRegion",          Side = DockSide.Bottom, Size = 190 }, //MachineControlRegion
            new DockPanelSpec { Id = "machinecontrol",    Title = "整机控制",     Region = "MachineControlRegion",          Side = DockSide.Bottom, Size = 190 },

            new DockPanelSpec { Id="scan1", Title="耦合曲线1", Region=ChartsModule.RegionOf("scan1"), Side=DockSide.Center },
            new DockPanelSpec { Id="scan2", Title="耦合曲线2", Region=ChartsModule.RegionOf("scan2"), Side=DockSide.Center },


            new DockPanelSpec { Id = "vision_rt",   Title = "视觉实时", Region = "VisionRealtimeRegion", Side = DockSide.Center, Order = 20 },
            new DockPanelSpec { Id = "vision_proc", Title = "视觉处理", Region = "VisionProcessRegion", Side = DockSide.Center, Order = 21 },
            new DockPanelSpec { Id = "dc65", Title = "DC65", Region = "Dc65Region", Side = DockSide.Right, Size = 380, Order = 7 },

            new DockPanelSpec { Id = "tcm1031", Title = "温控", Region = "Tcm1031Region", Side = DockSide.Right, Size = 380, Order = 5 },
            new DockPanelSpec { Id = "uvlamp",  Title = "UV 灯", Region = "UvLampRegion", Side = DockSide.Right, Size = 380, Order = 6 },



            new DockPanelSpec{Id = "tray",Title = "托盘",Region = "TrayRegion",Side = DockSide.Right},     // 或 DockSide.Center 作为主工作区Size = 420,Order = 4
        };


     


    }
}


//public sealed class XDockLayout : IDockLayoutProfile
//{
//    public string Name => "XDispenser";

//    public IReadOnlyList<DockPanelSpec> Panels { get; } = new[]
//    {
//            // ───────── 左侧：任务列表（常驻） ─────────
//            new DockPanelSpec
//            {
//                Id = "tasks", Title = "任务列表", Region = "TaskListRegion",
//                Side = DockSide.Left, Size = 440, CanClose = false
//            },

//            // ───────── 右侧：设备（同一侧 = 页签，Order 决定顺序） ─────────
//            new DockPanelSpec { Id = "manual",  Title = "手动",   Region = "ManualMotionRegion", Side = DockSide.Right, Size = 460, Order = 1 },
//            new DockPanelSpec { Id = "smu_a",   Title = "源表 A", Region = "SmuARegion",         Side = DockSide.Right, Size = 460, Order = 2 },
//            new DockPanelSpec { Id = "smu_b",   Title = "源表 B", Region = "SmuBRegion",         Side = DockSide.Right, Size = 460, Order = 3 },
//            new DockPanelSpec { Id = "tcm1031", Title = "温控",   Region = "Tcm1031Region",      Side = DockSide.Right, Size = 460, Order = 4 },
//            new DockPanelSpec { Id = "dc65",    Title = "DC65",   Region = "Dc65Region",         Side = DockSide.Right, Size = 460, Order = 5 },
//            new DockPanelSpec { Id = "uvlamp",  Title = "UV 灯",  Region = "UvLampRegion",       Side = DockSide.Right, Size = 460, Order = 6 },
//            new DockPanelSpec { Id = "tray",    Title = "托盘",   Region = "TrayRegion",         Side = DockSide.Right, Size = 460, Order = 7 },

//            // ───────── 底部：日志 + 整机控制 ─────────
//            new DockPanelSpec { Id = "log",            Title = "日志",     Region = "LogRegion",            Side = DockSide.Bottom, Size = 190, Order = 1 },
//            new DockPanelSpec { Id = "machinecontrol", Title = "整机控制", Region = "MachineControlRegion", Side = DockSide.Bottom, Size = 190, Order = 2 },

//            // ───────── 中央：曲线 + 视觉 ─────────
//            new DockPanelSpec { Id = "scan1",       Title = "耦合曲线1", Region = ChartsModule.RegionOf("scan1"), Side = DockSide.Center, Order = 1 },
//            new DockPanelSpec { Id = "scan2",       Title = "耦合曲线2", Region = ChartsModule.RegionOf("scan2"), Side = DockSide.Center, Order = 2 },
//            new DockPanelSpec { Id = "vision_rt",   Title = "视觉实时",  Region = "VisionRealtimeRegion",        Side = DockSide.Center, Order = 3 },
//            new DockPanelSpec { Id = "vision_proc", Title = "视觉处理",  Region = "VisionProcessRegion",         Side = DockSide.Center, Order = 4 }
//        };
//}



