using DM.Core.Logging;
using DM.Core.TaskList;
using DM.Motion.Services;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace DM.Motion.Manual.ViewModels
{
    public sealed class IoPoint : BindableBase
    {
        private bool _state;
        public IoPoint(string name) { Name = name; }
        public string Name { get; }
        public string Icon { get; set; }
        public bool State { get { return _state; } set { SetProperty(ref _state, value); } }   // 逻辑值：已按 Inverted 处理
        public string Group { get; set; }
        public bool CanClick { get; set; } = true;       // = IoConfig.Manual（仅输出）
    }

    public sealed class IOBoardMonitorViewModel : BindableBase
    {
        private readonly IMotionService _motion;
        private readonly ManualMotionService _manual;
        private readonly ITaskRunner _runner;
        private readonly IAppLogger _log;
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(300) };
        private string _lastError, _status = "";

        public IOBoardMonitorViewModel(IMotionService motion, ManualMotionService manual, ITaskRunner runner, IAppLogger log)
        {
            _motion = motion; _manual = manual; _runner = runner; _log = log;
            //foreach (var i in motion.Inputs) InPuts.Add(new IoPoint(i.Name));
            //foreach (var o in motion.Outputs) OutPuts.Add(new IoPoint(o.Name));

            foreach (var i in motion.Inputs.Where(x => !x.Hidden).OrderBy(x => x.Group ?? "~"))
                InPuts.Add(new IoPoint(i.Name) { Group = i.Group ?? "其他" });
            foreach (var o in motion.Outputs.Where(x => !x.Hidden).OrderBy(x => x.Group ?? "~"))
                OutPuts.Add(new IoPoint(o.Name) { Group = o.Group ?? "其他", Icon = o.Icon ?? "\uF013", CanClick = o.Manual });



            ClickCommand = new DelegateCommand<IoPoint>(OnClick);
            ClickGetInputStateCommand = new DelegateCommand(Refresh);     // 立即读一次；定时器不受影响
            _timer.Tick += (s, e) => Refresh();
        }

        public ObservableCollection<IoPoint> OutPuts { get; } = new ObservableCollection<IoPoint>();
        public ObservableCollection<IoPoint> InPuts { get; } = new ObservableCollection<IoPoint>();
        public DelegateCommand<IoPoint> ClickCommand { get; }
        public DelegateCommand ClickGetInputStateCommand { get; }
        public string Status { get { return _status; } private set { SetProperty(ref _status, value); } }

        public void Start() { _timer.Start(); Refresh(); }
        public void Stop() { _timer.Stop(); }                      // 只是界面刷新，与急停监控无关

        private async void OnClick(IoPoint p)
        {
            if (p == null) return;
            if (!p.CanClick) { Status = p.Name + " 不允许手动操作。"; return; }
            if (_runner.IsRunning) { Status = "任务运行中，不能手动操作输出。"; return; }
            try
            {
                await _manual.SetOutputAsync(p.Name, !p.State);       // 权限、联锁、审计
                p.State = _motion.GetOutput(p.Name);                  // 以读回值为准，不是"按钮点了就当成功"
                Status = "";
            }
            catch (Exception ex) { Status = p.Name + "：" + ex.Message; }
        }

        private void Refresh()
        {
            if (!_motion.IsConnected) return;
            try
            {
                foreach (var i in InPuts) i.State = _motion.GetInput(i.Name);
                foreach (var o in OutPuts) o.State = _motion.GetOutput(o.Name);
                _lastError = null;
            }
            catch (Exception ex)        // 单次失败不停止刷新，下个周期继续；同一错误只记一次日志
            {
                if (ex.Message != _lastError) { _lastError = ex.Message; _log.Warn("读取 IO 失败：" + ex.Message); }
            }
        }
    }
}
