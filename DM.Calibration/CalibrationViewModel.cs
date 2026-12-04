using DM.Core.Vision;
using DM.Motion.Services;
using Microsoft.Win32;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Calibration
{
    /// <summary>
    /// 九点标定对话框。
    /// 流程：采 9 组 Robot 点 → 自动移到每个点采 Cam → 求解 → 保存 .calib。
    /// </summary>
    public sealed class CalibrationViewModel : BindableBase, IDialogAware
    {
        private const int MaxPoints = 9;

        private readonly INinePointCalibrationService _calib;
        private readonly IMotionService _motion;
        private readonly ICalibrationVision _vision;

        private AffineMatrix _matrix;
        private CancellationTokenSource _cts;

        public CalibrationViewModel(
            INinePointCalibrationService calib,
            IMotionService motion,
            ICalibrationVision vision)
        {
            _calib = calib;
            _motion = motion;
            _vision = vision;

            // 轴下拉
            if (_motion != null)
            {
                foreach (var a in _motion.Axes)
                    if (!string.IsNullOrWhiteSpace(a.Name)) AxisOptions.Add(a.Name);
            }

            if (AxisOptions.Count > 0) AxisAKey = AxisOptions[0];
            AxisBKey = AxisOptions.Count > 1 ? AxisOptions[1] : AxisAKey;

            // 视觉流程下拉
            foreach (string n in _vision.ProcessNames)
                ProcessNames.Add(n);

            if (ProcessNames.Count > 0) SelectedProcessName = ProcessNames[0];

            Status = "先采 9 组 Robot 点，再执行自动采集 Cam。";

            CaptureRobotCommand = new DelegateCommand(OnCaptureRobot);
            SolveCommand = new DelegateCommand(OnSolve);
            SaveCommand = new DelegateCommand(OnSave);
            LoadCommand = new DelegateCommand(OnLoad);
            ConvertCommand = new DelegateCommand(OnConvert);
            ClearPointsCommand = new DelegateCommand(OnClearPoints);
            ManualAddPoint = new DelegateCommand(OnManualAddPoint);
            ManualSave = new DelegateCommand(OnManualSave);
            ExecuteAutoCalibCommand = new DelegateCommand(async () => await ExecuteAutoCalibAsync());
            StopAutoCalibCommand = new DelegateCommand(() => _cts?.Cancel());
            CloseCommand = new DelegateCommand(() => RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel)));
        }

        // ───────────────── 绑定属性 ─────────────────

        public string Title => "九点标定";

        public ObservableCollection<CalibrationPoint> Points { get; } = new ObservableCollection<CalibrationPoint>();
        public ObservableCollection<string> ProcessNames { get; } = new ObservableCollection<string>();
        public ObservableCollection<string> AxisOptions { get; } = new ObservableCollection<string>();

        private CalibrationPoint _selectedPoint;
        public CalibrationPoint SelectedPoint
        {
            get => _selectedPoint;
            set => SetProperty(ref _selectedPoint, value);
        }

        private string _selectedProcessName;
        public string SelectedProcessName
        {
            get => _selectedProcessName;
            set => SetProperty(ref _selectedProcessName, value);
        }

        private string _axisAKey;
        public string AxisAKey
        {
            get => _axisAKey;
            set => SetProperty(ref _axisAKey, value);
        }

        private string _axisBKey;
        public string AxisBKey
        {
            get => _axisBKey;
            set => SetProperty(ref _axisBKey, value);
        }

        private string _status;
        public string Status
        {
            get => _status;
            set => SetProperty(ref _status, value);
        }

        private double _testCamX, _testCamY, _testRobotX, _testRobotY;
        public double TestCamX { get => _testCamX; set => SetProperty(ref _testCamX, value); }
        public double TestCamY { get => _testCamY; set => SetProperty(ref _testCamY, value); }
        public double TestRobotX { get => _testRobotX; set => SetProperty(ref _testRobotX, value); }
        public double TestRobotY { get => _testRobotY; set => SetProperty(ref _testRobotY, value); }

        private double _inputRobotX, _inputRobotY, _inputCamX, _inputCamY;
        public double InputRobotX { get => _inputRobotX; set => SetProperty(ref _inputRobotX, value); }
        public double InputRobotY { get => _inputRobotY; set => SetProperty(ref _inputRobotY, value); }
        public double InputCamX { get => _inputCamX; set => SetProperty(ref _inputCamX, value); }
        public double InputCamY { get => _inputCamY; set => SetProperty(ref _inputCamY, value); }

        private double _moveVelocity = 20;
        public double MoveVelocity { get => _moveVelocity; set => SetProperty(ref _moveVelocity, value); }

        // ───────────────── 命令 ─────────────────

        public DelegateCommand CaptureRobotCommand { get; }
        public DelegateCommand SolveCommand { get; }
        public DelegateCommand SaveCommand { get; }
        public DelegateCommand LoadCommand { get; }
        public DelegateCommand ConvertCommand { get; }
        public DelegateCommand ClearPointsCommand { get; }
        public DelegateCommand ManualAddPoint { get; }
        public DelegateCommand ManualSave { get; }
        public DelegateCommand ExecuteAutoCalibCommand { get; }
        public DelegateCommand StopAutoCalibCommand { get; }
        public DelegateCommand CloseCommand { get; }

        // ───────────────── 采集 ─────────────────

        private void OnCaptureRobot()
        {
            if (Points.Count >= MaxPoints)
            {
                Status = "九点标定最多 9 组点。";
                return;
            }

            if (_motion == null || !_motion.IsConnected)
            {
                Status = "运动未连接，无法读取轴位置。";
                return;
            }

            if (string.IsNullOrWhiteSpace(AxisAKey) || string.IsNullOrWhiteSpace(AxisBKey) ||
                string.Equals(AxisAKey, AxisBKey, StringComparison.OrdinalIgnoreCase))
            {
                Status = "请选择两根不同的标定轴。";
                return;
            }

            try
            {
                var p = new CalibrationPoint
                {
                    Index = Points.Count + 1,
                    RobotX = _motion.GetPosition(AxisAKey),
                    RobotY = _motion.GetPosition(AxisBKey),
                    CamX = double.NaN,
                    CamY = double.NaN
                };

                Points.Add(p);
                SelectedPoint = p;
                Status = $"已采集第 {p.Index} 组 Robot：({p.RobotX:F4}, {p.RobotY:F4})";
            }
            catch (Exception ex)
            {
                Status = "读取轴位置失败：" + ex.Message;
            }
        }

        private void OnManualAddPoint()
        {
            if (Points.Count >= MaxPoints)
            {
                Status = "九点标定最多 9 组点。";
                return;
            }

            var p = new CalibrationPoint
            {
                Index = Points.Count + 1,
                RobotX = InputRobotX,
                RobotY = InputRobotY,
                CamX = InputCamX,
                CamY = InputCamY
            };

            Points.Add(p);
            SelectedPoint = p;
            Status = $"已手动添加第 {p.Index} 组点。";
        }

        private async Task ExecuteAutoCalibAsync()
        {
            if (_motion == null || !_motion.IsConnected)
            {
                Status = "运动未连接。";
                return;
            }

            if (Points.Count == 0)
            {
                Status = "请先采集 Robot 点。";
                return;
            }

            if (string.IsNullOrWhiteSpace(SelectedProcessName))
            {
                Status = "请先选择视觉流程（没接视觉时请手动填 Cam 坐标）。";
                return;
            }

            _cts?.Cancel();
            _cts?.Dispose();
            _cts = new CancellationTokenSource();
            var ct = _cts.Token;

            Status = "自动采集开始…";

            try
            {
                for (int i = 0; i < Points.Count; i++)
                {
                    ct.ThrowIfCancellationRequested();

                    CalibrationPoint p = Points[i];

                    await _motion.MoveAsync(AxisAKey, p.RobotX, false, MoveVelocity, ct);
                    await _motion.MoveAsync(AxisBKey, p.RobotY, false, MoveVelocity, ct);
                    await Task.Delay(300, ct);

                    VisionResult r = await _vision.AcquireAsync(SelectedProcessName, ct);

                    if (!r.Succeeded)
                    {
                        Status = "第 " + (i + 1) + " 点视觉失败：" + r.Error
                               + (r.StatusCode.HasValue ? "（状态 " + r.StatusCode + "）" : "");
                        return;                 // 不继续跑剩下的点
                    }

                    p.CamX = r.First.X;
                    p.CamY = r.First.Y;


                }

                Status = "采集完成，点击“执行标定”求矩阵。";
            }
            catch (OperationCanceledException)
            {
                Status = "自动采集已停止。";
            }
            catch (Exception ex)
            {
                Status = "自动采集异常：" + ex.Message;
            }
        }

        // ───────────────── 求解 / 保存 / 加载 ─────────────────

        private void OnSolve()
        {
            List<CalibPair> pairs = Points.Where(p => p.IsComplete).Select(p => p.ToPair()).ToList();

            if (pairs.Count < 3)
            {
                Status = $"至少需要 3 组完整点（Robot+Cam），当前 {pairs.Count} 组。";
                return;
            }

            if (!_calib.TrySolve(pairs, out AffineMatrix m, out CalibrationReport report, out string error))
            {
                Status = "标定失败：" + error;
                return;
            }

            _matrix = m;
            Status = "标定成功：" + m + "  " + report;
        }

        private void OnSave()
        {
            if (_matrix == null)
            {
                Status = "请先执行标定或加载文件。";
                return;
            }

            var dlg = new SaveFileDialog
            {
                Filter = "标定文件 (*.calib)|*.calib|所有文件 (*.*)|*.*",
                Title = "保存标定文件",
                FileName = "nine-point.calib"
            };

            if (dlg.ShowDialog() != true) return;

            try
            {
                _calib.Save(dlg.FileName, _matrix);
                Status = "已保存：" + dlg.FileName;
            }
            catch (Exception ex)
            {
                Status = "保存失败：" + ex.Message;
            }
        }

        private void OnLoad()
        {
            var dlg = new OpenFileDialog
            {
                Filter = "标定文件 (*.calib)|*.calib|所有文件 (*.*)|*.*",
                Title = "加载标定文件"
            };

            if (dlg.ShowDialog() != true) return;

            try
            {
                _matrix = _calib.Load(dlg.FileName);
                Status = "已加载：" + dlg.FileName + "  " + _matrix;
            }
            catch (Exception ex)
            {
                Status = "加载失败：" + ex.Message;
            }
        }

        private void OnManualSave()
        {
            OnSolve();
            if (_matrix != null) OnSave();
        }

        private void OnConvert()
        {
            if (_matrix == null)
            {
                Status = "请先标定或加载标定文件。";
                return;
            }

            _matrix.Apply(TestCamX, TestCamY, out double rx, out double ry);
            TestRobotX = rx;
            TestRobotY = ry;
            Status = $"转换完成：Robot=({rx:F4}, {ry:F4})";
        }

        private void OnClearPoints()
        {
            Points.Clear();
            SelectedPoint = null;
            Status = "点表已清空。";
        }

        // ───────────────── IDialogAware ─────────────────

        public event Action<IDialogResult> RequestClose;

        public bool CanCloseDialog() => true;

        public void OnDialogOpened(IDialogParameters parameters) { }

        public void OnDialogClosed()
        {
            _cts?.Cancel();
            _cts?.Dispose();
            _cts = null;
        }
    }
}
