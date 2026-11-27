using DM.Core.Data;
using DM.Core.TaskList;
using DM.Motion.Services;
using DM.Motion.Tasks;
using DM.UI.TaskEditing;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Markup;

namespace DM.Motion.TaskEditors
{
    /// <summary>运动类编辑器的公共基类：提供轴名、IO 名下拉列表（来自 machine.json）。</summary>
    public abstract class MotionEditorViewModel<TData> : TaskEditorViewModelBase<TData> where TData : BindableBase, new()
    {
        protected MotionEditorViewModel(ITaskTypeRegistry types, string typeKey, IMotionService motion, IDialogService dialogService) : base(types, typeKey)
        {
            _dialogs = dialogService;
            AxisNames = motion.Axes.Select(a => a.Name).ToList();
            OutputNames = motion.Outputs.Select(o => o.Name).ToList();
            InputNames = motion.Inputs.Select(i => i.Name).ToList();

        }

        private readonly IDialogService _dialogs;
        public IReadOnlyList<string> AxisNames { get; }
        public IReadOnlyList<string> OutputNames { get; }
        public IReadOnlyList<string> InputNames { get; }

        /// <summary>弹出“执行前/后 IO”对话框；确定后回写集合，ChangeTracker 会自动标脏。</summary>
        protected void EditIo(string title, ObservableCollection<IoStep> before, ObservableCollection<IoStep> after)
        {
            IoEditor.Edit(_dialogs, title, before, after, OutputNames, InputNames, !IsEditable);
        }

        /// <summary>列表里显示的摘要文本。</summary>
        protected static string IoSummaryText(ObservableCollection<IoStep> before, ObservableCollection<IoStep> after)
        {
            return "前置 " + IoStepScript.CountEnabled(before) + " 条 / 后置 " + IoStepScript.CountEnabled(after) + " 条";
        }
    }

    public sealed class SingleAxisEditorViewModel : MotionEditorViewModel<SingleAxisData>
    {
        public SingleAxisEditorViewModel(ITaskTypeRegistry t, IMotionService m, IDialogService d)
            : base(t, SingleAxisTaskType.TypeKey, m, d)
        {
            EditIoCommand = new DelegateCommand(() =>
            {
                EditIo("单轴运动 — 执行前/后 IO", Data.Before, Data.After);
                RaisePropertyChanged(nameof(IoSummary));
            }, () => IsEditable).ObservesProperty(() => IsEditable);
        }

        public Array Modes { get; } = Enum.GetValues(typeof(AxisMoveMode));

        public DelegateCommand EditIoCommand { get; }

        /// <summary>按钮旁显示的摘要。</summary>
        public string IoSummary { get { return IoSummaryText(Data.Before, Data.After); } }
    }

    public sealed class Line2EditorViewModel : MotionEditorViewModel<Line2Data>
    {
        public Line2EditorViewModel(ITaskTypeRegistry t, IMotionService m, IDialogService d)
              : base(t, Line2TaskType.TypeKey, m, d)
        {
            EditIoCommand = new DelegateCommand(() =>
            {
                EditIo("直线插补 — 执行前/后 IO", Data.Before, Data.After);
                RaisePropertyChanged(nameof(IoSummary));
            }, () => IsEditable).ObservesProperty(() => IsEditable);
        }

        public DelegateCommand EditIoCommand { get; }

        public string IoSummary { get { return IoSummaryText(Data.Before, Data.After); } }
    }

    public sealed class IoExecutionEditorViewModel : MotionEditorViewModel<IoExecutionData>
    {
        public IoExecutionEditorViewModel(ITaskTypeRegistry t, IMotionService m, IDialogService d)
           : base(t, IoExecutionTaskType.TypeKey, m, d) { }
    }



    public sealed class MultiAxisEditorViewModel : MotionEditorViewModel<MultiAxisData>
    {
        private readonly IMotionService _motion;
        private readonly IParameterPicker _picker;
        private MultiAxisItem _sel;

        public MultiAxisEditorViewModel(ITaskTypeRegistry t, IMotionService m, IParameterPicker picker, IDialogService d)
            : base(t, MultiAxisTaskType.TypeKey, m, d)
        {
            _motion = m; _picker = picker;

            AddCommand = new DelegateCommand(() =>
            {
                var it = new MultiAxisItem
                {
                    Priority = Data.Items.Count == 0 ? 1 : Data.Items.Max(x => x.Priority) + 1,
                    Axis = AxisNames.FirstOrDefault() ?? ""
                };
                Data.Items.Add(it); Selected = it;
            }, () => IsEditable).ObservesProperty(() => IsEditable);

            RemoveCommand = new DelegateCommand(() =>
            {
                var s = Selected; if (s == null) return;
                int i = Data.Items.IndexOf(s); Data.Items.Remove(s);
                Selected = Data.Items.Count == 0 ? null : Data.Items[Math.Min(i, Data.Items.Count - 1)];
            }, () => IsEditable && Selected != null)
                .ObservesProperty(() => IsEditable).ObservesProperty(() => Selected);

            UpCommand = new DelegateCommand(() => Move(-1),
                () => IsEditable && Selected != null && Data.Items.IndexOf(Selected) > 0)
                .ObservesProperty(() => Selected);

            DownCommand = new DelegateCommand(() => Move(1),
                () => IsEditable && Selected != null && Data.Items.IndexOf(Selected) < Data.Items.Count - 1)
                .ObservesProperty(() => Selected);

            PickCommand = new DelegateCommand(() =>
            {
                string k = _picker.Pick(Selected.BindKey, true);
                if (k != null) { Selected.BindKey = k; Selected.UseBinding = true; }
            }, () => IsEditable && Selected != null).ObservesProperty(() => Selected);

            ClearBindCommand = new DelegateCommand(() =>
            {
                Selected.BindKey = ""; Selected.UseBinding = false;
            }, () => IsEditable && Selected != null).ObservesProperty(() => Selected);

            GetPosCommand = new DelegateCommand(() =>
            {
                try
                {
                    Selected.Position = _motion.GetPosition(Selected.Axis);
                    Selected.IsAbsolute = true; Selected.UseBinding = false;
                }
                catch (Exception ex) { PosError = ex.Message; }
            }, () => IsEditable && Selected != null && !string.IsNullOrWhiteSpace(Selected.Axis))
                .ObservesProperty(() => Selected);

            // ★ 新增：当前选中轴的前后 IO
            EditIoCommand = new DelegateCommand(() =>
            {
                var it = Selected; if (it == null) return;
                EditIo("轴 " + it.Axis + " — 执行前/后 IO", it.Before, it.After);
                it.NotifyIoChanged();                 // 让卡片上的 IoSummary 刷新
            }, () => IsEditable && Selected != null)
                .ObservesProperty(() => IsEditable).ObservesProperty(() => Selected);
        }

        public MultiAxisItem Selected { get { return _sel; } set { SetProperty(ref _sel, value); } }

        private string _posErr = "";
        public string PosError { get { return _posErr; } set { SetProperty(ref _posErr, value); } }

        public DelegateCommand AddCommand { get; }
        public DelegateCommand RemoveCommand { get; }
        public DelegateCommand UpCommand { get; }
        public DelegateCommand DownCommand { get; }
        public DelegateCommand PickCommand { get; }
        public DelegateCommand ClearBindCommand { get; }
        public DelegateCommand GetPosCommand { get; }

        /// <summary>★ 新增：编辑当前轴的前后 IO。</summary>
        public DelegateCommand EditIoCommand { get; }

        private void Move(int d)
        {
            int i = Data.Items.IndexOf(Selected), j = i + d;
            if (j < 0 || j >= Data.Items.Count) return;
            var s = Selected; Data.Items.Move(i, j); Selected = s;
        }

        protected override void OnLoaded() { Selected = Data.Items.FirstOrDefault(); }

        public string PlanText
        {
            get
            {
                var en = Data.Items.Where(x => x.Enabled).OrderBy(x => x.Priority).GroupBy(x => x.Priority)
                             .Select(g => "P" + g.Key + ": " + string.Join(" + ", g.Select(x => x.Axis + "(" + x.PosText + ")")));
                string t = string.Join("  ->  ", en);
                return t.Length == 0 ? "当前没有启用动作。" : t;
            }
        }
    }
}
