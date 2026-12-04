using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Core
{
    //public interface IDc65LampService : IInstrumentService
    //{
    //    bool IsBusy { get; }
    //    string PortName { get; }
    //    int AvailableChannelCount { get; }
    //    int LastAppliedIntensity { get; }

    //    Task ApplyIntensityAsync(int value);
    //    Task ApplyChannelsAsync(IReadOnlyCollection<int> channels, bool turnOn);
    //    Task TurnOffAllAsync();
    //}

    /// <summary>DC65 视觉光源控制器：4 通道，每通道一个亮度（0~0xFFF）。</summary>
    public interface IDc65LampService : IInstrumentService
    {
        bool IsBusy { get; }
        string PortName { get; }
        int AvailableChannelCount { get; }
        int LastAppliedBrightness { get; }

        Task ApplyBrightnessAsync(int brightness);
        Task ApplyChannelsAsync(IReadOnlyCollection<int> channels, bool turnOn);
        Task TurnOffAllAsync();
    }
}
