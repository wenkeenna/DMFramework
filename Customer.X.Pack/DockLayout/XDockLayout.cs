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

            new DockPanelSpec
            {
                Id = "tray",
                Title = "托盘",
                Region = "TrayRegion",
                Side = DockSide.Right,     // 或 DockSide.Center 作为主工作区
                Size = 420,
                Order = 4
            }
        };
    }
}
