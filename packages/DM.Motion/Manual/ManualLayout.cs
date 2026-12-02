using DM.Motion.Services;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Motion.Manual
{
    public enum ButtonPressState { Down, Up }
    public enum JogMode { Step, Continuous }

    public sealed class ManualSlot
    {
        public int Row { get; set; }
        public int Col { get; set; }
        public string Axis { get; set; }
        public bool Positive { get; set; }
        public string Label { get; set; }
        public string Icon { get; set; }
        public DelegateCommand<object> PressCommand { get; set; }     // 载入时由 ViewModel 赋值
    }

    public sealed class ManualPad
    {
        public ManualPad(string title) { Title = title; }
        public string Title { get; set; }
        public List<ManualSlot> Slots { get; set; } = new List<ManualSlot>();

        public static ManualSlot S(int row, int col, string axis, bool positive, string label, string icon = null)
        { return new ManualSlot { Row = row, Col = col, Axis = axis, Positive = positive, Label = label, Icon = icon }; }

        public static ManualPad Cross(string title, string hAxis, string vAxis, string hName = "X", string vName = "Y")
        {
            var p = new ManualPad(title);
            if (hAxis != null) { p.Slots.Add(S(1, 0, hAxis, false, hName + "-", "\uE851")); p.Slots.Add(S(1, 2, hAxis, true, hName + "+", "\uE850")); }
            if (vAxis != null) { p.Slots.Add(S(0, 1, vAxis, false, vName + "-", "\uE84d")); p.Slots.Add(S(2, 1, vAxis, true, vName + "+", "\uE84c")); }
            return p;
        }
    }

    public sealed class ManualAxis : BindableBase
    {
        private double _pos;
        public ManualAxis(string axis) { Axis = axis; }
        public string Axis { get; }
        public double Position { get { return _pos; } set { SetProperty(ref _pos, value); } }
    }

    public sealed class StepSizeVm : BindableBase
    {
        public static readonly double DefaultStep = 0.001;
        private static readonly double[] Defaults = { 0.0001, 0.0002, 0.0005, 0.001, 0.002, 0.005, 0.01, 0.1, 1, 2 };
        private double _step = DefaultStep;
        public StepSizeVm() { StepOptions = new ObservableCollection<double>(Defaults); }
        public string Lab { get; set; }
        public ObservableCollection<double> StepOptions { get; }
        public double StepSize
        {
            get { return _step; }
            set { if (value <= 0) return; if (!StepOptions.Contains(value)) StepOptions.Add(value); SetProperty(ref _step, value); }
        }
    }

    public sealed class ManualGroup : BindableBase
    {
        private bool _active, _sync; private string _ctrl = "点动";
        public string Name { get; set; }
        public List<ManualPad> Pads { get; set; } = new List<ManualPad>();
        /// <summary>同步轴对，写一个方向即可，载入时自动补成双向。</summary>
        public Dictionary<string, string> SyncPairs { get; set; } = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

        public bool SupportsSyncMode => SyncPairs.Count > 0;
        public bool IsActivation { get { return _active; } set { SetProperty(ref _active, value); } }
        public bool IsSyncModeEnabled { get { return _sync; } set { SetProperty(ref _sync, value); } }
        public string CtrlLab { get { return _ctrl; } set { SetProperty(ref _ctrl, value); } }
        public DelegateCommand<object> ActivationCommand { get; set; }
        public ObservableCollection<ManualAxis> Axes { get; } = new ObservableCollection<ManualAxis>();
        public ObservableCollection<StepSizeVm> StepSizes { get; } = new ObservableCollection<StepSizeVm>();
    }

    public interface IManualLayout { IReadOnlyList<ManualGroup> Build(); }

    public sealed class DefaultManualLayout : IManualLayout
    {
        private readonly IMotionService _motion;
        public DefaultManualLayout(IMotionService motion) { _motion = motion; }
        public IReadOnlyList<ManualGroup> Build()
        {
            var g = new ManualGroup { Name = "全部轴" };
            foreach (var a in _motion.Axes)
                g.Pads.Add(new ManualPad(a.Name) { Slots = { ManualPad.S(1, 0, a.Name, false, "-"), ManualPad.S(1, 2, a.Name, true, "+") } });
            return new[] { g };
        }
    }
}
