using DM.Core.Vision;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Vision.VisionMaster.ViewModels
{
    public sealed class VisionProcessViewModel : BindableBase
    {
        private readonly IVisionSolution _vision;
        private readonly IVisionModuleHost _host;

        public VisionProcessViewModel(IVisionSolution vision, IVisionModuleHost host)
        {
            _vision = vision;
            _host = host;

            RunCommand = new DelegateCommand(async () => await RunAsync());
            RefreshCommand = new DelegateCommand(Refresh);

            _vision.Loaded += OnVisionLoaded;

            Refresh();
        }

        public ObservableCollection<string> ProcessNames { get; } = new ObservableCollection<string>();

        private string _selectedProcess;
        public string SelectedProcess
        {
            get => _selectedProcess;
            set
            {
                if (!SetProperty(ref _selectedProcess, value)) return;
                Module = _host.GetProcessModule(value);
                ResultText = "未执行";
            }
        }

        private object _module;
        public object Module
        {
            get => _module;
            private set
            {
                if (ReferenceEquals(_module, value)) return;
                _module = value;
                RaisePropertyChanged();
            }
        }

        private string _resultText = "未执行";
        public string ResultText
        {
            get => _resultText;
            private set => SetProperty(ref _resultText, value);
        }

        public DelegateCommand RunCommand { get; }
        public DelegateCommand RefreshCommand { get; }

        private void Refresh()
        {
            ProcessNames.Clear();
            foreach (string n in _vision.GetProcessNames()) ProcessNames.Add(n);

            if (ProcessNames.Count > 0) SelectedProcess = ProcessNames[0];
            else ResultText = "没有可用的视觉流程";
        }

        private async Task RunAsync()
        {
            if (string.IsNullOrWhiteSpace(SelectedProcess))
            {
                ResultText = "请先选择流程。";
                return;
            }

            ResultText = "执行中…";

            try
            {
                VisionResult r = await _vision.RunAsync(SelectedProcess, CancellationToken.None);

                if (!r.Succeeded)
                {
                    ResultText = "失败：" + r.Error;
                    return;
                }

                VisionTarget t = r.First;
                ResultText = $"OK  X={t.X:F3}  Y={t.Y:F3}  A={t.Angle:F3}  ({r.ElapsedMs:F0}ms)";
            }
            catch (Exception ex)
            {
                ResultText = "异常：" + ex.Message;
            }
            finally
            {
                Module = _host.GetProcessModule(SelectedProcess);
            }
        }

        private void OnVisionLoaded(object sender, VisionLoadEventArgs e)
        {
            Ui(() =>
            {
                ProcessNames.Clear();

                foreach (string name in e.ProcessNames)
                    ProcessNames.Add(name);

                if (ProcessNames.Count > 0)
                    SelectedProcess = ProcessNames[0];

                LoadedAtText = e.IsLoaded
                    ? "视觉加载于 " + e.LoadedAtLocal.ToString("yyyy-MM-dd HH:mm:ss")
                    : (string.IsNullOrEmpty(e.Error) ? "视觉未加载" : "加载失败：" + e.Error);

                ResultText = e.IsLoaded
                    ? "已加载 " + e.ProcessNames.Count + " 个流程"
                    : "视觉方案未加载";
            });
        }

        private string _loadedAtText = "视觉未加载";
        public string LoadedAtText
        {
            get => _loadedAtText;
            private set => SetProperty(ref _loadedAtText, value);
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
