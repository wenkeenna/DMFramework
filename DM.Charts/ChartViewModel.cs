using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Threading;

namespace DM.Charts
{
    public sealed class ChannelToggle : BindableBase
    {
        private bool _on = true;
        public int Index { get; set; }
        public string Name { get; set; }
        public System.Windows.Media.Brush Brush { get; set; }
        public bool Visible { get { return _on; } set { SetProperty(ref _on, value); } }
    }

    /// <summary>
    /// 每 40ms 检查一次服务的版本号，有变化才通知视图重绘（采集再快也最多 25 帧/秒）。只在视图显示期间运行。
    /// 必须在 UI 线程创建。
    /// </summary>
    public sealed class ChartViewModel : BindableBase
    {
        private readonly ChartService _svc;
        private readonly DispatcherTimer _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(40) };
        private readonly HashSet<int> _hidden = new HashSet<int>();
        private ChartSnapshot _last;
        private int _seen = -1;
        private bool _auto = true;

        public ChartViewModel(ChartService svc) { _svc = svc; _timer.Tick += (s, e) => Tick(); }

        public event Action<ChartSnapshot> RenderRequested;
        public ObservableCollection<ChannelToggle> Toggles { get; } = new ObservableCollection<ChannelToggle>();
        public bool AutoScale { get { return _auto; } set { if (SetProperty(ref _auto, value)) Redraw(); } }
        public string ChartId => _svc.Id;
        public bool IsHidden(int i) { return _hidden.Contains(i); }

        public void Start() { _seen = -1; _timer.Start(); Tick(); }
        public void Stop() { _timer.Stop(); }
        public void Clear() { _svc.Clear(); }
        public string Csv() { return ChartService.ToCsv(_last ?? _svc.Snapshot()); }
        public bool HasData => _last != null && _last.X.Length > 0;

        public void SetVisible(int index, bool visible)
        { if (visible) _hidden.Remove(index); else _hidden.Add(index); Redraw(); }

        private void Tick()
        {
            if (_svc.Version == _seen) return;
            _last = _svc.Snapshot(); _seen = _last.Version;
            SyncToggles(_last);
            RenderRequested?.Invoke(_last);
        }

        private void Redraw() { if (_last != null) RenderRequested?.Invoke(_last); }

        /// <summary>通道名变化（新一次采集、通道数变了）才重建勾选框。</summary>
        private void SyncToggles(ChartSnapshot s)
        {
            if (s.Names.SequenceEqual(Toggles.Select(t => t.Name))) return;
            Toggles.Clear(); _hidden.Clear();
            for (int i = 0; i < s.Names.Length; i++)
                Toggles.Add(new ChannelToggle { Index = i, Name = s.Names[i], Brush = ChartPalette.Brush(i) });
        }
    }

    internal static class ChartPalette
    {
        private static readonly System.Drawing.Color[] P =
        {
            System.Drawing.Color.FromArgb(31, 119, 180), System.Drawing.Color.FromArgb(255, 127, 14), System.Drawing.Color.FromArgb(44, 160, 44),
            System.Drawing.Color.FromArgb(214, 39, 40), System.Drawing.Color.FromArgb(148, 103, 189), System.Drawing.Color.FromArgb(140, 86, 75),
            System.Drawing.Color.FromArgb(227, 119, 194), System.Drawing.Color.FromArgb(127, 127, 127)
        };
        public static System.Drawing.Color Color(int i) { return P[i % P.Length]; }
        public static System.Windows.Media.Brush Brush(int i)
        {
            var c = Color(i); var b = new System.Windows.Media.SolidColorBrush(System.Windows.Media.Color.FromRgb(c.R, c.G, c.B)); b.Freeze(); return b;
        }
    }
}
