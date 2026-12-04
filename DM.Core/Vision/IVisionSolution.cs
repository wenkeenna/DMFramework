using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Core.Vision
{
    public sealed class VisionTarget
    {
        public double X { get; set; }
        public double Y { get; set; }
        public double Angle { get; set; }
    }

    public sealed class VisionResult
    {
        public bool Succeeded { get; set; }
        public string Error { get; set; }
        public double ElapsedMs { get; set; }
        /// <summary>流程返回的状态码（没配状态输出时为 null）。</summary>
        public int? StatusCode { get; set; }
        public VisionTarget[] Targets { get; set; } = new VisionTarget[0];

        public VisionTarget First =>
            Targets != null && Targets.Length > 0 ? Targets[0] : null;

        public static VisionResult Fail(string error, int? statusCode = null)
        {
            return new VisionResult { Succeeded = false, Error = error, StatusCode = statusCode };
        }
    }

    public sealed class VisionProcessMap
    {
        public string Name { get; set; }
        /// <summary>状态输出名（例如 "Status"）。为空表示该流程没有状态，直接取数据。</summary>
        public string StatusOutput { get; set; }

        /// <summary>状态等于这个值才算 OK。默认 1。</summary>
        public int OkValue { get; set; } = 1;

        public string XOutput { get; set; } = "X";
        public string YOutput { get; set; } = "Y";
        public string AngleOutput { get; set; } = "Angle";
        public int TimeoutMs { get; set; } = 3000;
    }

    public interface IVisionSolution : IDisposable
    {
        string SolutionPath { get; }
        string SolutionName { get; }
        bool IsLoaded { get; }

        Task<bool> LoadAsync(CancellationToken ct);
        Task SaveAsync(CancellationToken ct);
        Task CloseAsync();

        IReadOnlyList<string> GetProcessNames();
        Task<VisionResult> RunAsync(string processName, CancellationToken ct);
        Task<bool> SetRealtimeEnabledAsync(bool enabled, CancellationToken ct);

        /// <summary>加载完成（成功或失败）都会触发。可能在任意线程，订阅方自行切 UI。</summary>
        event EventHandler<VisionLoadEventArgs> Loaded;
    }


    /// <summary>把海康模块对象交给界面控件用。DM.Core 不依赖 VMControls，所以返回 object。</summary>
    public interface IVisionModuleHost
    {
        /// <summary>取某个流程对应的模块（给 VmRenderControl.ModuleSource 用）。</summary>
        object GetProcessModule(string processName);

        /// <summary>实时模块。</summary>
        object RealtimeModule { get; }
    }

}
