using DM.InstrumentLib.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.Keithley2400
{
    public interface IKeithley2400Service : ISmuService
    {
        // 可在此扩展 2400 特有功能（如四线制 Remote Sense 开关 :SYST:RSEN ON）
        bool IsFourWireMode { get; }
        System.Threading.Tasks.Task SetFourWireModeAsync(bool enable);
    }
}
