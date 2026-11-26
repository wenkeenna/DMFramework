using DM.Core.Data;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Parameters.Services
{
    public sealed class ParameterPicker : IParameterPicker
    {
        private readonly IDialogService _dialogs;
        public ParameterPicker(IDialogService dialogs) { _dialogs = dialogs; }

        public string Pick(string current = null, bool onlyNumeric = false)
        {
            string key = null;
            _dialogs.ShowDialog("ParameterPickerDialog",
                new DialogParameters { { "Current", current }, { "Numeric", onlyNumeric } },
                r => { if (r.Result == ButtonResult.OK) key = r.Parameters.GetValue<string>("Key"); });
            return key;                    // ShowDialog 是模态，回调同步执行完才返回
        }
    }
}
