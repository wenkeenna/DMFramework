using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Core
{
    public enum SourceMode
    {
        Voltage,
        Current
    }

    /// <summary>
    /// 源表品类通用接口：主程序测试流程只依赖此接口，即可在 B2900 和 2400 之间无缝切换
    /// </summary>
    public interface ISmuService : IInstrumentService
    {
        string DeviceIdn { get; }
        SourceMode CurrentMode { get; }
        double CurrentVoltage { get; }
        double CurrentAmperage { get; }
        bool IsOutputOn { get; }

        Task SetModeAsync(SourceMode mode);
        Task SetSourceAsync(double targetValue, double complianceLimit);
        Task SetOutputAsync(bool isOn);
        Task<(double Voltage, double Current)> MeasureOnceAsync();
    }
}
