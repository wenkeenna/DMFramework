using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Core
{
    public interface ITcm1031Service : IInstrumentService
    {
        bool IsRunning { get; }
        double CurrentTemp { get; }
        double TargetTemp { get; }

        Task StartTempControlAsync();
        Task StopTempControlAsync();
        Task SetTargetTempAsync(double value);
    }
}
