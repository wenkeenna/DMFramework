using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Core.Shell
{
    public enum DockSide { Left, Right, Bottom, Center }

    public sealed class DockPanelSpec
    {
        public string Id { get; set; }              // 唯一且固定，保存布局靠它
        public string Title { get; set; }
        public string Region { get; set; }          // Prism 区域名
        public DockSide Side { get; set; }
        public double Size { get; set; }            // Left/Right 为宽，Bottom 为高，0=默认
        public int Order { get; set; }              // 同侧页签顺序
        public bool CanClose { get; set; } = true;
    }

    public interface IDockLayoutProfile
    {
        string Name { get; }                        // 机型标识，用作布局文件名
        IReadOnlyList<DockPanelSpec> Panels { get; }
    }

    /// <summary>客户没有注册布局时使用。</summary>
    public sealed class DefaultDockLayout : IDockLayoutProfile
    {
        public string Name => "Default";
        public IReadOnlyList<DockPanelSpec> Panels { get; } = new[]
        {
            new DockPanelSpec { Id = "tasks", Title = "任务列表", Region = "TaskListRegion", Side = DockSide.Left, Size = 440, CanClose = false },
            new DockPanelSpec { Id = "log",   Title = "日志",     Region = "LogRegion",      Side = DockSide.Bottom, Size = 190 }
        };
    }
}
