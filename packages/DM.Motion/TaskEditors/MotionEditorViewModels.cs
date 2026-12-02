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
        private readonly IMotionService _motion; 
        private readonly IDialogService _dialogs; 
        private readonly IParameterPicker _picker;
        private string _status = "";
        protected MotionEditorViewModel(ITaskTypeRegistry types, string typeKey, IMotionService motion, IDialogService dialogs, IParameterPicker picker) : base(types, typeKey)
        {
            _motion = motion; _dialogs = dialogs; _picker = picker;
            AxisNames = motion.Axes.Select(a => a.Name).ToList();
            OutputNames = motion.Outputs.Select(o => o.Name).ToList();
            InputNames = motion.Inputs.Select(i => i.Name).ToList();

        }

   
        public IReadOnlyList<string> AxisNames { get; }
        public IReadOnlyList<string> OutputNames { get; }
        public IReadOnlyList<string> InputNames { get; }

        public string Status { get { return _status; } protected set { SetProperty(ref _status, value); } }

        /// <summary>弹出参数选择窗口（只列数值参数），取消返回 null。</summary>
        protected string Pick(string current) { return _picker.Pick(current, true); }

        /// <summary>读轴当前位置；失败（未连接等）把原因写到 Status。</summary>
        protected bool TryReadPos(string axis, out double pos)
        {
            pos = 0; Status = "";
            if (string.IsNullOrWhiteSpace(axis)) { Status = "请先选择轴。"; return false; }
            try { pos = _motion.GetPosition(axis.Trim()); Status = "已获取 " + axis + " 当前位置：" + pos; return true; }
            catch (System.Exception ex) { Status = "获取当前位置失败：" + ex.Message; return false; }
        }

        protected void EditIo(string title, ObservableCollection<IoStep> before, ObservableCollection<IoStep> after)
        { 
            IoEditor.Edit(_dialogs, title, before, after, OutputNames, InputNames, !IsEditable); 
        }
    }


    public sealed class SingleAxisEditorViewModel : MotionEditorViewModel<SingleAxisData>
    {
        public SingleAxisEditorViewModel(ITaskTypeRegistry t, IMotionService m, IDialogService d, IParameterPicker p)
            : base(t, SingleAxisTaskType.TypeKey, m, d, p)
        {
            PickBindCommand = new DelegateCommand(() => { string k = Pick(Data.BindKey); if (k != null) { Data.BindKey = k; Data.UseBinding = true; } },
                                                  () => IsEditable).ObservesProperty(() => IsEditable);
            ClearBindCommand = new DelegateCommand(() => { Data.BindKey = ""; Data.UseBinding = false; },
                                                   () => IsEditable).ObservesProperty(() => IsEditable);
            GetPosCommand = new DelegateCommand(() =>
            {
                double v;
                if (!TryReadPos(Data.Axis, out v)) return;
                Data.Position = v; Data.UseBinding = false;
                if (Data.Mode != AxisMoveMode.Absolute) Data.Mode = AxisMoveMode.Absolute;      // 当前位置只对绝对运动有意义
            }, () => IsEditable).ObservesProperty(() => IsEditable);
            EditIoCommand = new DelegateCommand(() => EditIo("单轴前后IO - " + Data.Axis, Data.Before, Data.After));
        }

        public Array Modes { get; } = Enum.GetValues(typeof(AxisMoveMode));
        public DelegateCommand PickBindCommand { get; }
        public DelegateCommand ClearBindCommand { get; }
        public DelegateCommand GetPosCommand { get; }
        public DelegateCommand EditIoCommand { get; }
    }
    public sealed class Line2EditorViewModel : MotionEditorViewModel<Line2Data>
    {
        public Line2EditorViewModel(ITaskTypeRegistry t, IMotionService m, IDialogService d, IParameterPicker p)
            : base(t, Line2TaskType.TypeKey, m, d, p)
        {
            PickBindACommand = new DelegateCommand(() => { string k = Pick(Data.KeyA); if (k != null) { Data.KeyA = k; Data.BindA = true; } }, () => IsEditable).ObservesProperty(() => IsEditable);
            PickBindBCommand = new DelegateCommand(() => { string k = Pick(Data.KeyB); if (k != null) { Data.KeyB = k; Data.BindB = true; } }, () => IsEditable).ObservesProperty(() => IsEditable);
            ClearBindACommand = new DelegateCommand(() => { Data.KeyA = ""; Data.BindA = false; }, () => IsEditable).ObservesProperty(() => IsEditable);
            ClearBindBCommand = new DelegateCommand(() => { Data.KeyB = ""; Data.BindB = false; }, () => IsEditable).ObservesProperty(() => IsEditable);
            ReadPosCommand = new DelegateCommand(() =>
            {
                double a, b;
                if (!TryReadPos(Data.AxisA, out a) || !TryReadPos(Data.AxisB, out b)) return;
                Data.TargetA = a; Data.TargetB = b; Data.BindA = Data.BindB = false; Data.IsAbsolute = true;
                Status = "已读取：" + Data.AxisA + "=" + a + "，" + Data.AxisB + "=" + b;
            }, () => IsEditable).ObservesProperty(() => IsEditable);
            EditIoCommand = new DelegateCommand(() => EditIo("直线插补前后IO - " + Data.AxisA + "," + Data.AxisB, Data.Before, Data.After));
        }

        public DelegateCommand PickBindACommand { get; }
        public DelegateCommand PickBindBCommand { get; }
        public DelegateCommand ClearBindACommand { get; }
        public DelegateCommand ClearBindBCommand { get; }
        public DelegateCommand ReadPosCommand { get; }
        public DelegateCommand EditIoCommand { get; }
    }


    public sealed class IoExecutionEditorViewModel : MotionEditorViewModel<IoExecutionData>
    {
        public IoExecutionEditorViewModel(ITaskTypeRegistry t, IMotionService m, IDialogService d, IParameterPicker p)
           : base(t, IoExecutionTaskType.TypeKey, m, d, p) { }
    }



    public sealed class MultiAxisEditorViewModel : MotionEditorViewModel<MultiAxisData>
    {
        private readonly IMotionService _motion;
        private readonly IParameterPicker _picker;
        private MultiAxisItem _sel;

        public MultiAxisEditorViewModel(ITaskTypeRegistry t, IMotionService m, IDialogService d, IParameterPicker p)
            : base(t, MultiAxisTaskType.TypeKey, m, d, p)
        {
            _motion = m;
            _picker = p;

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


            ClearBindCommand = new DelegateCommand(() =>
            {
                Selected.BindKey = ""; Selected.UseBinding = false;
            }, () => IsEditable && Selected != null).ObservesProperty(() => Selected);

            PickCommand = new DelegateCommand(() => { string k = Pick(Selected.BindKey); if (k != null) { Selected.BindKey = k; Selected.UseBinding = true; } },
                                        () => IsEditable && Selected != null).ObservesProperty(() => Selected);
            GetPosCommand = new DelegateCommand(() =>
            {
                double v; if (!TryReadPos(Selected.Axis, out v)) return;
                Selected.Position = v; Selected.IsAbsolute = true; Selected.UseBinding = false;
            }, () => IsEditable && Selected != null && !string.IsNullOrWhiteSpace(Selected.Axis)).ObservesProperty(() => Selected);
            EditIoCommand = new DelegateCommand(() => EditIo("轴动作前后IO - " + Selected.Axis, Selected.Before, Selected.After),
                                                () => Selected != null).ObservesProperty(() => Selected);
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

        /// <summary>编辑当前轴的前后 IO。</summary>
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
