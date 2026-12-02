using DM.InstrumentLib.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.KeysightB2900
{
    public interface IKeysightB2900Service : ISmuService
    {
        // 若 B2900 有专属功能（如双通道切换），可在此扩展
    }
}
