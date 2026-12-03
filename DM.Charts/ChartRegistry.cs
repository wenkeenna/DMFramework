using DM.Core.Charts;
using DM.Core.Logging;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Charts
{
    internal sealed class NullChartService : IChartService
    {
        public static readonly NullChartService Instance = new NullChartService();
        public string Id => "";
        public void Begin(string t, string x, string y, IReadOnlyList<string> c) { }
        public void Add(double x, params double[] v) { }
        public void AddMarker(string n, double x) { }
        public void Clear() { }
    }

    public sealed class ChartRegistry : IChartRegistry
    {
        private readonly Dictionary<string, ChartService> _m = new Dictionary<string, ChartService>(StringComparer.OrdinalIgnoreCase);
        private readonly HashSet<string> _warned = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        private readonly object _g = new object();
        private readonly IAppLogger _log;
        public ChartRegistry(IAppLogger log) { _log = log; }

        public ChartService Declare(ChartDef d)
        {
            lock (_g)
            {
                if (_m.ContainsKey(d.Id)) throw new InvalidOperationException("图表 ID 重复：" + d.Id);
                return _m[d.Id] = new ChartService(d);
            }
        }

        public ChartService Find(string id) { lock (_g) { ChartService s; return _m.TryGetValue(id ?? "", out s) ? s : null; } }
        public IReadOnlyList<string> Ids { get { lock (_g) return _m.Keys.ToList(); } }
        public bool TryGet(string id, out IChartService c) { c = Find(id); return c != null; }

        public IChartService Get(string id)
        {
            ChartService s = Find(id);
            if (s != null) return s;
            bool first; lock (_g) first = _warned.Add(id ?? "");
            if (first) _log.Warn("图表 “" + id + "” 没有声明，曲线数据被忽略（已声明：" + string.Join("、", Ids) + "）。");
            return NullChartService.Instance;
        }
    }

    /// <summary>XAML 里直接写的 ChartView 没有依赖注入，由模块登记数据源。</summary>
    internal static class ChartHost { public static ChartRegistry Registry; }
}
