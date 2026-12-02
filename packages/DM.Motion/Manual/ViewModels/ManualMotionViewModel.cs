using DM.Core.Events;
using DM.Core.Logging;
using DM.Core.TaskList;
using DM.Motion.Models;
using DM.Motion.Services;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;

namespace DM.Motion.Manual.ViewModels
{


    /// <summary>
    /// 点动：模式"点动"= 按下走一步（步距按轴选）；模式"连续"= 按住连续走、松开停；按住 Ctrl 点按钮临时按连续。
    /// 面板显示时每 100ms 读一次轴状态，未连接时不读。运行任务时不允许手动运动。
    /// </summary>
    public sealed class ManualMotionViewModel : BindableBase
    {
        private readonly ManualMotionService _manual;
        private readonly IMotionService _motion;
        private readonly IManualLayout _layout;
        private readonly ITaskRunner _runner;
        private readonly IAppLogger _log;
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        private string _jogAxis;
        private string _lastError;
        private int _pressId;
        private bool _ctrlDown;
        public ObservableCollection<ManualGroup> Groups { get; } = new ObservableCollection<ManualGroup>();

        private ManualGroup _activeGroup;
        public ManualGroup ActiveGroup { get => _activeGroup; set => SetProperty(ref _activeGroup, value); }

        private double _manualSpeed = 1;
        public double ManualSpeed { get => _manualSpeed; set => SetProperty(ref _manualSpeed, value); }

        private JogMode _jogMode = JogMode.Step;
        public JogMode JogMode { get => _jogMode; set => SetProperty(ref _jogMode, value); }

        public DelegateCommand RefreshCommand { get; }
        public DelegateCommand<object> SetManualSpeedCommand { get; }

        public ManualMotionViewModel(ManualMotionService manual, IMotionService motion, IManualLayout layout,
                                     ITaskRunner runner, IAppLogger log, IEventAggregator events)
        {
            _manual = manual; _motion = motion; _layout = layout; _runner = runner; _log = log;

            events.GetEvent<EmergencyStopEvent>().Subscribe(m =>
            {
                if (m == null || !m.IsActive) return;
                _pressId++; _jogAxis = null;
                _log.Info("急停触发，已停止手动运动。");
            }, ThreadOption.UIThread, true);

            RefreshCommand = new DelegateCommand(LoadLayout);
            SetManualSpeedCommand = new DelegateCommand<object>(o =>
            {
                double v;
                if (o != null && double.TryParse(Convert.ToString(o, CultureInfo.InvariantCulture),
                        NumberStyles.Float, CultureInfo.InvariantCulture, out v) && v > 0)
                    ManualSpeed = v;
            });

            LoadLayout();
            //_timer.Tick += (s, e) => PollPositions();
            _timer.Tick += (s, e) => { PollCtrl(); PollPositions(); };

            _timer.Start();
        }

        public void StopPolling() { _timer.Stop(); ReleaseJog(); }
        public void StartPolling() { _timer.Start(); }

        // ───── 布局：ManualGroup/ManualPad/ManualSlot（布局模型）→ AxisGroupVm/JogPadVm/JogButtonVm（界面模型）─────
        private void LoadLayout()
        {
            Groups.Clear();
            var existing = new HashSet<string>(_motion.Axes.Select(a => a.Name), StringComparer.OrdinalIgnoreCase);

            foreach (ManualGroup group in _layout.Build())
            {
                var pairs = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                foreach (var kv in group.SyncPairs)
                    if (existing.Contains(kv.Key) && existing.Contains(kv.Value)) { pairs[kv.Key] = kv.Value; pairs[kv.Value] = kv.Key; }
                group.SyncPairs = pairs;

                group.ActivationCommand = new DelegateCommand<object>(OnActivation);
                group.CtrlLab = "点动"; group.IsActivation = false; group.IsSyncModeEnabled = false;
                group.Axes.Clear(); group.StepSizes.Clear();

                foreach (ManualPad p in group.Pads)
                {
                    p.Slots.RemoveAll(s =>
                    {
                        bool bad = string.IsNullOrWhiteSpace(s.Axis) || !existing.Contains(s.Axis);
                        if (bad) _log.Warn("手动布局里的轴未在运动配置中定义，按钮已跳过：" + s.Axis + "（" + s.Label + "）");
                        return bad;
                    });
                    foreach (ManualSlot s in p.Slots)
                    {
                        ManualSlot slot = s; ManualGroup grp = group;
                        slot.PressCommand = new DelegateCommand<object>(o => OnPressObj(grp, slot, o));
                        if (!group.Axes.Any(a => string.Equals(a.Axis, slot.Axis, StringComparison.OrdinalIgnoreCase)))
                            group.Axes.Add(new ManualAxis(slot.Axis));
                    }
                }
                group.Pads.RemoveAll(p => p.Slots.Count == 0);
                foreach (ManualAxis a in group.Axes) group.StepSizes.Add(new StepSizeVm { Lab = a.Axis });
                if (group.Pads.Count > 0) Groups.Add(group);
            }
            ActiveGroup = Groups.FirstOrDefault();
        }

        private void OnPressObj(ManualGroup g, ManualSlot s, object o)
        {
            ButtonPressState st;
            if (o is ButtonPressState) st = (ButtonPressState)o;
            else if (!(o is string && Enum.TryParse((string)o, true, out st))) return;
            if (st == ButtonPressState.Down && Keyboard.FocusedElement is ComboBox) return;   // 只在按下检查焦点，抬起必须放行
            OnPress(g, s.Axis, s.Positive, st);
        }


        private void OnActivation(object obj)
        {
            foreach (var grp in Groups)
            {
                if (grp.Name != obj.ToString()) { grp.IsActivation = false; grp.CtrlLab = "点动"; JogMode = JogMode.Step; }
                else grp.IsActivation = true;
                grp.IsSyncModeEnabled = false;
            }
        }

        private static double StepOf(ManualGroup group, string axisKey)
        { return group.StepSizes.Where(p => p.Lab == axisKey).Select(p => p.StepSize).DefaultIfEmpty(StepSizeVm.DefaultStep).First(); }

        // ───── 按钮按下 / 抬起 ─────
        private async void OnPress(ManualGroup group, string axisKey, bool positive, ButtonPressState state)
        {
            if (state == ButtonPressState.Up) { _pressId++; ReleaseJog(); return; }
            if (state == ButtonPressState.Down) PollCtrl();
            int id = ++_pressId;
            try
            {
                if (_runner.IsRunning) { Report("任务运行中，不能手动运动。"); return; }
                string partner = null;
                bool sync = group != null && group.IsSyncModeEnabled && group.SyncPairs.TryGetValue(axisKey, out partner);
                double step = StepOf(group, axisKey);

                if (sync)
                {
                    if (JogMode != JogMode.Step) return;
                    await _manual.StepPairAsync(axisKey, partner, positive, step, ManualSpeed, CancellationToken.None);
                }
                else if (JogMode == JogMode.Step)
                    await _manual.StepAsync(axisKey, positive, step, ManualSpeed, CancellationToken.None);
                else
                {
                    _jogAxis = axisKey;
                    await _manual.JogStartAsync(axisKey, positive, ManualSpeed);
                    if (id != _pressId) ReleaseJog();
                }
            }
            catch (AxisBusyException) { }
            catch (Exception ex) { _jogAxis = null; Report(axisKey + " 手动运动失败：" + ex.Message); }
        }

        private void ReleaseJog()
        {
            string axis = _jogAxis; _jogAxis = null;
            if (axis == null) return;
            try { _manual.JogStop(axis); } catch (Exception ex) { Report("停止 " + axis + " 失败：" + ex.Message); }
        }

        // ───── Ctrl 临时切换连续模式 ─────
        public void CtrlJogOverrideDown()
        {
            if (JogMode != JogMode.Continuous) JogMode = JogMode.Continuous;
            foreach (var grp in Groups) grp.CtrlLab = grp.IsActivation ? "连续" : "点动";
        }

        public void CtrlJogOverrideUp()
        {
            //if (JogMode != JogMode.Step) JogMode = JogMode.Step;
            //foreach (var grp in Groups)
            //{
            //    if (!grp.IsActivation) continue;
            //    grp.CtrlLab = "点动";
            //    foreach (var axis in grp.Axes)
            //    {
            //        try { _manual.Stop(axis.Axis); }
            //        catch (Exception ex) { Report("停止 " + axis.Axis + " 失败：" + ex.Message); }
            //    }
            //}

            if (JogMode != JogMode.Step) JogMode = JogMode.Step;
            foreach (var grp in Groups) if (grp.IsActivation) grp.CtrlLab = "点动";
            ReleaseJog();


        }

        // ───── 位置刷新 ─────
        private void PollPositions()
        {
            if (!_motion.IsConnected) return;
            foreach (var g in Groups)
                foreach (var a in g.Axes)
                {
                    try { a.Position = _motion.GetPosition(a.Axis); }
                    catch (Exception ex) { Report("读取 " + a.Axis + " 位置失败：" + ex.Message); }
                }
        }

        private void PollCtrl()
        {
            bool down = (Keyboard.GetKeyStates(Key.LeftCtrl) & KeyStates.Down) != 0
                     || (Keyboard.GetKeyStates(Key.RightCtrl) & KeyStates.Down) != 0;
            if (down == _ctrlDown) return;
            _ctrlDown = down;
            if (down) CtrlJogOverrideDown(); else CtrlJogOverrideUp();
        }


        private void Report(string msg)
        {
            if (msg == _lastError) return;
            _lastError = msg; _log.Warn(msg);
        }
    }
}
