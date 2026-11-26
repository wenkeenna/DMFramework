using DM.Core.Shell;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack
{
    public sealed class XDockLayout : IDockLayoutProfile
    {
        public string Name => "XDispenser";
        public IReadOnlyList<DockPanelSpec> Panels { get; } = new[]
        {
            new DockPanelSpec { Id = "tasks",  Title = "任务列表", Region = "TaskListRegion",     Side = DockSide.Left,   Size = 440, CanClose = false },
            new DockPanelSpec { Id = "plot",   Title = "耦合数据",     Region = "PlotRegion",         Side = DockSide.Center },
            new DockPanelSpec { Id = "manual", Title = "手动",     Region = "ManualMotionRegion", Side = DockSide.Right,  Size = 520, Order = 1 },
            new DockPanelSpec { Id = "inst",   Title = "仪表",     Region = "InstrumentRegion",   Side = DockSide.Right,  Order = 2 },
            new DockPanelSpec { Id = "log",    Title = "日志",     Region = "LogRegion",          Side = DockSide.Bottom, Size = 190 }, //MachineControlRegion
            new DockPanelSpec { Id = "machinecontrol",    Title = "整机控制",     Region = "MachineControlRegion",          Side = DockSide.Bottom, Size = 190 }
        };
    }
}
