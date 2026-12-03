using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.TrayMap.Tasks
{
    /// <summary>托盘取点任务的参数（序列化进任务列表）。</summary>
    public sealed class GetTrayPointData : BindableBase
    {
        private string _trayId = "TrayA";
        private string _xKey = "TrayPick.X";
        private string _yKey = "TrayPick.Y";

        /// <summary>托盘 Id（TrayProfile 里声明的之一）。</summary>
        public string TrayId
        {
            get => _trayId;
            set => SetProperty(ref _trayId, value ?? "");
        }

        /// <summary>X 输出键，格式 Root.Child。</summary>
        public string XKey
        {
            get => _xKey;
            set => SetProperty(ref _xKey, value ?? "");
        }

        /// <summary>Y 输出键，格式 Root.Child。</summary>
        public string YKey
        {
            get => _yKey;
            set => SetProperty(ref _yKey, value ?? "");
        }
    }
}
