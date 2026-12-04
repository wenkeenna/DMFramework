using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Core
{
    public interface IUvLampService : IInstrumentService
    {
        bool IsBusy { get; }
        int AvailableChannelCount { get; }
        int LastAppliedIntensity { get; }
        string PortName { get; }

        Task ApplyIntensityAsync(int value);
        Task ApplyChannelsAsync(byte channelMask);
        Task TurnOffAllAsync();
    }
}
