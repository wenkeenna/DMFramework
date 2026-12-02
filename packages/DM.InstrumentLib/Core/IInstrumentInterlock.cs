using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Core
{
    /// <summary>
    /// 通用联动钩子接口
    /// </summary>
    public interface IInstrumentInterlock
    {
        Task OnOpenedAsync(IInstrumentService sender);
        Task OnClosingAsync(IInstrumentService sender);

        Task<bool> OnBeforeActionAsync(IInstrumentService sender, string actionName);
        Task OnAfterActionAsync(IInstrumentService sender, string actionName);
    }
}
