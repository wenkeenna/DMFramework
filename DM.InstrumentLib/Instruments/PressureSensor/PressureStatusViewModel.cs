using DM.InstrumentLib.Core;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Media;

namespace DM.InstrumentLib.Instruments.PressureSensor
{
    /// <summary>底部状态栏：压力最大值 + 报警颜色。</summary>
    /// <summary>
    /// 底部状态栏：左 XYZ / 右 XYZ / 点胶 Z 分组显示，每组单独判断超限（超限的那组变红）。
    /// </summary>
    public sealed class PressureStatusViewModel : BindableBase
    {
        private static readonly Brush Normal = new SolidColorBrush(Color.FromRgb(0x37, 0x41, 0x51));
        private static readonly Brush Alarm = new SolidColorBrush(Color.FromRgb(0xC0, 0x39, 0x2B));
        private static readonly Brush Offline = new SolidColorBrush(Color.FromRgb(0x9C, 0xA3, 0xAF));

        private readonly IPressureMonitor _monitor;

        public PressureStatusViewModel(IPressureMonitor monitor)
        {
            _monitor = monitor;
            _monitor.PropertyChanged += (_, __) => RaiseAll();
        }

        // ───── 三组文本 ─────
        public string LeftText { get { return Format("L", Left); } }
        public string RightText { get { return Format("R", Right); } }
        public string GlueText { get { return Glue == null ? "G --" : "G " + Glue.Value.ToString("F3"); } }

        // ───── 三组颜色（每组独立判断）─────
        public Brush LeftBrush { get { return BrushFor(Left); } }
        public Brush RightBrush { get { return BrushFor(Right); } }
        public Brush GlueBrush { get { return BrushFor(Glue); } }

        // ───── 悬停详情 ─────
        public string Detail
        {
            get
            {
                PressureSnapshot c = _monitor.Current;
                if (c == null || !_monitor.IsConnected) return "压力传感器未连接";

                return
                    "左 X " + c.LeftX.ToString("F3") + " / Y " + c.LeftY.ToString("F3") + " / Z " + c.LeftZ.ToString("F3") + "\n" +
                    "右 X " + c.RightX.ToString("F3") + " / Y " + c.RightY.ToString("F3") + " / Z " + c.RightZ.ToString("F3") + "\n" +
                    "点胶 Z " + c.GlueZ.ToString("F3") + "\n" +
                    "阈值 " + _monitor.Threshold.ToString("F3") + "    更新 " + c.LastUpdatedLocal.ToString("HH:mm:ss");
            }
        }

        // ───── 内部 ─────
        private double[] Left
        {
            get
            {
                PressureSnapshot c = _monitor.Current;
                return c == null ? null : new[] { c.LeftX, c.LeftY, c.LeftZ };
            }
        }

        private double[] Right
        {
            get
            {
                PressureSnapshot c = _monitor.Current;
                return c == null ? null : new[] { c.RightX, c.RightY, c.RightZ };
            }
        }

        private double? Glue
        {
            get
            {
                PressureSnapshot c = _monitor.Current;
                return c == null ? (double?)null : c.GlueZ;
            }
        }

        private static string Format(string tag, double[] v)
        {
            return v == null
                ? tag + " --"
                : tag + " " + v[0].ToString("F3") + "/" + v[1].ToString("F3") + "/" + v[2].ToString("F3");
        }

        private Brush BrushFor(double[] v)
        {
            if (!_monitor.IsConnected || v == null) return Offline;
            return v.Any(x => Math.Abs(x) >= _monitor.Threshold) ? Alarm : Normal;
        }

        private Brush BrushFor(double? v)
        {
            if (!_monitor.IsConnected || !v.HasValue) return Offline;
            return Math.Abs(v.Value) >= _monitor.Threshold ? Alarm : Normal;
        }

        private void RaiseAll()
        {
            RaisePropertyChanged(nameof(LeftText));
            RaisePropertyChanged(nameof(RightText));
            RaisePropertyChanged(nameof(GlueText));
            RaisePropertyChanged(nameof(LeftBrush));
            RaisePropertyChanged(nameof(RightBrush));
            RaisePropertyChanged(nameof(GlueBrush));
            RaisePropertyChanged(nameof(Detail));
        }
    }
}
