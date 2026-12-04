using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Core.Vision
{
    /// <summary>视觉方案加载完成（成功或失败）时的事件参数。</summary>
    public sealed class VisionLoadEventArgs : EventArgs
    {
        public bool IsLoaded { get; set; }

        /// <summary>加载完成时间（失败时为尝试时间）。</summary>
        public DateTime LoadedAtLocal { get; set; }

        /// <summary>加载成功后方案里的流程名；失败时为空。</summary>
        public IReadOnlyList<string> ProcessNames { get; set; } = new string[0];

        /// <summary>失败原因；成功时为 null。</summary>
        public string Error { get; set; }
    }
}
