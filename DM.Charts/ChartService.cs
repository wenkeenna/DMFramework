using DM.Core.Charts;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Charts
{
    public sealed class ChartMarker { public string Name; public double X; }

    public sealed class ChartSnapshot
    {
        public int Version, Run;                  // Run：每次 Begin/Clear 加 1，界面据此重新适应视图
        public string Title, XLabel, YLabel;
        public string[] Names;
        public double[] X;
        public double[][] Y;
        public ChartMarker[] Markers;
    }

    public sealed class ChartService : IChartService
    {
        private readonly object _g = new object();
        private readonly List<double> _x = new List<double>();
        private readonly List<List<double>> _y = new List<List<double>>();
        private readonly List<string> _names = new List<string>();
        private readonly List<ChartMarker> _m = new List<ChartMarker>();
        private readonly int _max;
        private bool _fixed;
        private int _version, _run;
        private string _title, _xl = "", _yl = "";

        public ChartService(ChartDef d) { Id = d.Id; DefaultTitle = d.Title; _title = d.Title; _max = Math.Max(100, d.MaxPoints); }

        public string Id { get; }
        public string DefaultTitle { get; }
        public int Version => Volatile.Read(ref _version);

        public void Begin(string title, string xLabel, string yLabel, IReadOnlyList<string> channels)
        {
            lock (_g)
            {
                Reset();
                _title = string.IsNullOrWhiteSpace(title) ? DefaultTitle : title; _xl = xLabel ?? ""; _yl = yLabel ?? "";
                _fixed = channels != null && channels.Count > 0;
                if (_fixed) foreach (string n in channels) AddChannel(n);
                _run++; _version++;
            }
        }

        public void Add(double x, params double[] values)
        {
            try
            {
                lock (_g)
                {
                    if (values == null || values.Length == 0) return;
                    if (!_fixed) while (_y.Count < values.Length) AddChannel(null);
                    _x.Add(x);
                    for (int c = 0; c < _y.Count; c++) _y[c].Add(c < values.Length ? values[c] : double.NaN);
                    if (_x.Count > _max)
                    {
                        int cut = _x.Count - _max + _max / 10;
                        _x.RemoveRange(0, cut);
                        foreach (var l in _y) l.RemoveRange(0, cut);
                    }
                    _version++;
                }
            }
            catch (Exception) { }
        }

        public void AddMarker(string name, double x)
        { lock (_g) { _m.Add(new ChartMarker { Name = name ?? "", X = x }); _version++; } }

        public void Clear() { lock (_g) { Reset(); _run++; _version++; } }

        public ChartSnapshot Snapshot()
        {
            lock (_g)
                return new ChartSnapshot
                {
                    Version = _version,
                    Run = _run,
                    Title = _title,
                    XLabel = _xl,
                    YLabel = _yl,
                    Names = _names.ToArray(),
                    X = _x.ToArray(),
                    Y = _y.Select(l => l.ToArray()).ToArray(),
                    Markers = _m.ToArray()
                };
        }

        /// <summary>宽格式 CSV：X, CH1, CH2…；无值的单元格留空。</summary>
        public static string ToCsv(ChartSnapshot s)
        {
            var sb = new StringBuilder(Esc(s.XLabel.Length == 0 ? "X" : s.XLabel));
            foreach (string n in s.Names) sb.Append(',').Append(Esc(n));
            sb.Append("\r\n");
            for (int i = 0; i < s.X.Length; i++)
            {
                sb.Append(F(s.X[i]));
                for (int c = 0; c < s.Y.Length; c++) { sb.Append(','); if (!double.IsNaN(s.Y[c][i])) sb.Append(F(s.Y[c][i])); }
                sb.Append("\r\n");
            }
            return sb.ToString();
        }

        private void Reset() { _x.Clear(); _y.Clear(); _names.Clear(); _m.Clear(); }

        private void AddChannel(string name)
        {
            _names.Add(string.IsNullOrWhiteSpace(name) ? "CH" + (_names.Count + 1) : name);
            var l = new List<double>(_x.Count);
            for (int i = 0; i < _x.Count; i++) l.Add(double.NaN);
            _y.Add(l);
        }

        private static string F(double d) { return d.ToString("R", CultureInfo.InvariantCulture); }
        private static string Esc(string s) { return s.IndexOfAny(new[] { ',', '"', '\r', '\n' }) >= 0 ? "\"" + s.Replace("\"", "\"\"") + "\"" : s; }
    }
}
