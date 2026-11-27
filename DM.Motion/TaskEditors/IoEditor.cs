using DM.Motion.Tasks;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Motion.TaskEditors
{
    public static class IoEditor
    {
        /// <summary>弹窗编辑一组前后IO；确定后把结果写回 before/after（原集合对象不变，内容替换）。</summary>
        public static void Edit(IDialogService dialogs, string title, ObservableCollection<IoStep> before, ObservableCollection<IoStep> after,
                                IReadOnlyList<string> outputs, IReadOnlyList<string> inputs, bool readOnly)
        {
            dialogs.ShowDialog("IoActionDialog", new DialogParameters
        { { "Title", title }, { "Before", before.ToList() }, { "After", after.ToList() }, { "Outputs", outputs }, { "Inputs", inputs }, { "ReadOnly", readOnly } },
            r =>
            {
                if (r.Result != ButtonResult.OK) return;
                Replace(before, r.Parameters.GetValue<List<IoStep>>("Before"));
                Replace(after, r.Parameters.GetValue<List<IoStep>>("After"));
            });
        }
        private static void Replace(ObservableCollection<IoStep> t, List<IoStep> src) { t.Clear(); foreach (var s in src) t.Add(s); }
    }
}
