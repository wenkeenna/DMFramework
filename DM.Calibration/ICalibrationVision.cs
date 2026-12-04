using DM.Core.Vision;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Calibration
{
    public interface ICalibrationVision
    {
        IReadOnlyList<string> ProcessNames { get; }
        Task<VisionResult> AcquireAsync(string processName, CancellationToken ct);
    }

    /// <summary>没接视觉时的空实现：流程列表为空，取点永远失败，但不会让标定界面崩。</summary>
    public sealed class NullCalibrationVision : ICalibrationVision
    {
        public IReadOnlyList<string> ProcessNames { get; } = new string[0];

        public Task<VisionResult> AcquireAsync(string processName, CancellationToken ct)
        {
            return Task.FromResult(VisionResult.Fail("未配置视觉（没有注册 ICalibrationVision）。"));
        }
    }

    /// <summary>把 IVisionSolution 适配成标定用的窄接口。</summary>
    public sealed class VisionCalibrationSource : ICalibrationVision
    {
        private readonly IVisionSolution _vision;

        public VisionCalibrationSource(IVisionSolution vision) { _vision = vision; }

        public IReadOnlyList<string> ProcessNames => _vision.GetProcessNames();

        public Task<VisionResult> AcquireAsync(string processName, CancellationToken ct)
        {
            return _vision.RunAsync(processName, ct);
        }
    }
}
