using DM.Core.TaskList;
using DM.TrayMap.Services;
using DM.TrayMap.Tasks;
using DM.UI.TaskEditing;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Markup;

namespace DM.TrayMap.ViewModels
{
    public sealed class GetTrayPointEditorViewModel : TaskEditorViewModelBase<GetTrayPointData>
    {
        private readonly ITrayGridService _trays;

        public GetTrayPointEditorViewModel(ITaskTypeRegistry types, ITrayGridService trays)
            : base(types, GetTrayPointTaskType.TypeKey)
        {
            _trays = trays;
        }

        /// <summary>下拉框：当前项目声明的所有托盘。</summary>
        public string[] TrayIds
        {
            get { return _trays.GetAllTrays().Keys.ToArray(); }
        }

        /// <summary>数据里的托盘已不存在时，自动选第一个。</summary>
        protected override void OnLoaded()
        {
            string[] ids = TrayIds;
            if (ids.Length == 0) return;

            if (Array.IndexOf(ids, Data.TrayId) < 0)
                Data.TrayId = ids[0];
        }
    }
}
