using DM.Core.Events;
using DM.Motion.Services;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;

namespace DM.Motion.Sequence
{
    public sealed class MachineControlViewModel : BindableBase
    {
        private readonly ISequenceService _seq; private readonly EStopService _estop; private readonly MotionService _motion;
        private CancellationTokenSource _cts;
        private string _status = "", _progress = ""; private bool _busy;

        public MachineControlViewModel(ISequenceService seq, EStopService estop, MotionService motion, IEventAggregator ea)
        {
            _seq = seq; _estop = estop; _motion = motion;
            seq.Progress += (n, t) => DM.UI.UiThread.Post(() => { if (!string.IsNullOrEmpty(t)) Progress = t; });
            ea.GetEvent<EmergencyStopEvent>().Subscribe(m =>
            {
                if (m != null && m.IsActive) { var c = _cts; if (c != null) c.Cancel(); }     // 急停：取消正在运行的流程
                RaisePropertyChanged(nameof(IsEmergency));
            }, ThreadOption.UIThread, true);

            HomeCommand = new DelegateCommand(() => Run("Home"), () => !Busy && !IsEmergency && Has("Home")).ObservesProperty(() => Busy);
            ResetCommand = new DelegateCommand(() => Run("Reset"), () => !Busy && !IsEmergency && Has("Reset")).ObservesProperty(() => Busy);
            StopCommand = new DelegateCommand(() => { var c = _cts; if (c != null) c.Cancel(); _motion.StopAll(); Status = "已停止。"; });
            EStopCommand = new DelegateCommand(() => _estop.Trigger("界面急停按钮"));
            ClearEStopCommand = new DelegateCommand(() =>
            {
                string e = _estop.Reset();
                Status = e ?? "";
                RaisePropertyChanged(nameof(IsEmergency));
            });
        }

        public bool IsEmergency => _estop.IsActive;
        public bool Busy { get { return _busy; } private set { SetProperty(ref _busy, value); } }
        public string Status { get { return _status; } private set { SetProperty(ref _status, value); } }
        public string Progress { get { return _progress; } private set { SetProperty(ref _progress, value); } }
        public DelegateCommand HomeCommand { get; }
        public DelegateCommand ResetCommand { get; }
        public DelegateCommand StopCommand { get; }
        public DelegateCommand EStopCommand { get; }
        public DelegateCommand ClearEStopCommand { get; }

        private bool Has(string n) { return _seq.Names.Contains(n, StringComparer.OrdinalIgnoreCase); }

        private async void Run(string name)
        {
            var errs = _seq.Validate(name);
            if (errs.Count > 0) { Status = string.Join("\n", errs); return; }
            if (MessageBox.Show("确定执行“" + name + "”吗？设备将按流程运动。", "整机控制", MessageBoxButton.OKCancel, MessageBoxImage.Question) != MessageBoxResult.OK) return;
            Busy = true; Status = name + " 运行中…"; _cts = new CancellationTokenSource();
            try { await _seq.RunAsync(name, _cts.Token); Status = name + " 完成。"; Progress = ""; }
            catch (OperationCanceledException) { Status = name + " 已取消。"; }
            catch (Exception ex) { _motion.StopAll(); Status = name + " 失败：" + ex.Message; }     // 失败时停掉其余轴
            finally { _cts.Dispose(); _cts = null; Busy = false; }
        }
    }
}
