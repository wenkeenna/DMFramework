using DM.Core.Vision;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Vision.VisionMaster.ViewModels
{
    public sealed class VisionRealTimeViewModel : BindableBase
    {
        private readonly IVisionSolution _vision;
        private readonly IVisionModuleHost _host;
        private readonly IDialogService _dialogs;

        public VisionRealTimeViewModel(IVisionSolution vision, IVisionModuleHost host, IDialogService dialogs)
        {
            _vision = vision;
            _host = host;
            _dialogs = dialogs;

            ToggleRealtimeCommand = new DelegateCommand(async () => await ToggleAsync());
            EditCommand = new DelegateCommand(() => _dialogs.ShowDialog("VisionEditView"));
            ReloadCommand = new DelegateCommand(async () => await ReloadAsync());


            _vision.Loaded += OnVisionLoaded;
            UpdateStatus(_vision.IsLoaded, DateTime.Now, null);
            //Module = _host.RealtimeModule;
            //StatusText = _vision.IsLoaded ? "视觉已加载" : "视觉未加载";
        }

        private object _module;
        public object Module
        {
            get => _module;
            private set
            {
                if (ReferenceEquals(_module, value)) return;   // 同一实例不重复触发，避免控件重挂载
                _module = value;
                RaisePropertyChanged();
            }
        }

        private bool _isRunning;
        public bool IsRunning
        {
            get => _isRunning;
            private set => SetProperty(ref _isRunning, value);
        }

        private string _statusText = "";
        public string StatusText
        {
            get => _statusText;
            private set => SetProperty(ref _statusText, value);
        }

        public DelegateCommand ToggleRealtimeCommand { get; }
        public DelegateCommand EditCommand { get; }
        public DelegateCommand ReloadCommand { get; }

        private async Task ToggleAsync()
        {
            try
            {
                IsRunning = !IsRunning;

                bool ok = await _vision.SetRealtimeEnabledAsync(IsRunning, CancellationToken.None);

                Module = _host.RealtimeModule;
                StatusText = ok
                    ? (IsRunning ? "实时运行中" : "实时已停止")
                    : "实时切换失败（方案未加载？）";
            }
            catch (Exception ex)
            {
                StatusText = "实时异常：" + ex.Message;
            }
        }

        private async Task ReloadAsync()
        {
            try
            {
                StatusText = "正在重新加载…";

                await _vision.CloseAsync();
                bool ok = await _vision.LoadAsync(CancellationToken.None);

                Module = _host.RealtimeModule;
                StatusText = ok ? "已重新加载" : "加载失败，详见日志";
            }
            catch (Exception ex)
            {
                StatusText = "重新加载异常：" + ex.Message;
            }
        }


        private void OnVisionLoaded(object sender, VisionLoadEventArgs e)
        {
            Ui(() =>
            {
                if (e.IsLoaded)
                {
                    Module = _host.RealtimeModule;
                    UpdateStatus(true, e.LoadedAtLocal, null);
                }
                else
                {
                    Module = null;
                    UpdateStatus(false, e.LoadedAtLocal, e.Error);
                }
            });
        }

        private void UpdateStatus(bool loaded, DateTime at, string error)
        {
            if (!loaded)
            {
                StatusText = string.IsNullOrEmpty(error) ? "视觉未加载" : "加载失败：" + error;
                return;
            }

            StatusText = "视觉已加载 " + at.ToString("HH:mm:ss");
        }

        private static void Ui(Action action)
        {
            System.Windows.Threading.Dispatcher d =
                System.Windows.Application.Current == null ? null : System.Windows.Application.Current.Dispatcher;

            if (d == null || d.CheckAccess()) action();
            else d.BeginInvoke(action);
        }

    }
}
