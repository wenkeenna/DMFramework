using DM.Core.Actions;
using DM.Core.Common;
using DM.Core.Data;
using DM.Core.TaskList;
using DM.Engine.Common;
using DM.Engine.TaskList;
using DM.Motion.Services;
using DM.Scripting;
using DM.Scripting.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Motion.Tasks
{
    public sealed class MultiAxisItem : BindableBase
    {
        private bool _enabled = true, _abs = true, _useBinding;
        private int _priority = 1;
        private string _axis = "", _bindKey = "";
        private double _position, _velocity = 10;

        public bool Enabled { get { return _enabled; } set { SetProperty(ref _enabled, value); } }
        public int Priority { get { return _priority; } set { SetProperty(ref _priority, value); } }
        public string Axis { get { return _axis; } set { SetProperty(ref _axis, value ?? ""); } }
        public bool IsAbsolute { get { return _abs; } set { SetProperty(ref _abs, value); } }
        public double Position { get { return _position; } set { SetProperty(ref _position, value); } }
        public double Velocity { get { return _velocity; } set { SetProperty(ref _velocity, value); } }   // 0=轴默认
        public bool UseBinding { get { return _useBinding; } set { SetProperty(ref _useBinding, value); } }
        public string BindKey { get { return _bindKey; } set { SetProperty(ref _bindKey, value ?? ""); } }
        public ObservableCollection<IoStep> Before { get; } = new ObservableCollection<IoStep>();
        public ObservableCollection<IoStep> After { get; } = new ObservableCollection<IoStep>();

        public string IoSummary => "前:" + IoStepScript.CountEnabled(Before) + " / 后:" + IoStepScript.CountEnabled(After);

        /// <summary>弹窗改完 IO 后调用，让卡片上的 IoSummary 刷新。</summary>
        public void NotifyIoChanged()
        {
            RaisePropertyChanged(nameof(IoSummary));
        }

        public string PosText => UseBinding ? "@" + BindKey : Position.ToString(System.Globalization.CultureInfo.InvariantCulture);

      

    
    }

    public sealed class MultiAxisData : BindableBase
    {
        public ObservableCollection<MultiAxisItem> Items { get; } = new ObservableCollection<MultiAxisItem>();
    }

    /// <summary>同优先级并行，不同优先级升序串行；每根轴独立走"前置IO→运动→后置IO"（与旧版一致）。</summary>
    public sealed class MultiAxisTaskType : JsonTaskType<MultiAxisData>, ITaskConvertible
    {
        public const string TypeKey = "multi-axis";
        public MultiAxisTaskType() : base(TypeKey, "多轴运动", "轴控制", "MultiAxisEditorView",
            "多根轴按优先级分组运动：同优先级并行，不同优先级依次执行；每根轴可带前后 IO。")
        { }

        public string TargetTypeKey => ScriptTaskType.TypeKey;
        public string Convert(string data) { return ToScript(Plan(TaskJson.Deserialize<MultiAxisData>(data))); }

        private static List<List<MultiAxisItem>> Plan(MultiAxisData d)
        {
            var items = d.Items.Where(x => x != null && x.Enabled).ToList();
            if (items.Count == 0) throw new InvalidOperationException("没有启用的动作。");
            foreach (var i in items)
            {
                string ax = MotionScript.Need(i.Axis, "轴");
                if (i.Priority <= 0) throw new InvalidOperationException("轴 " + ax + "：优先级必须大于 0。");
                if (i.Velocity < 0) throw new InvalidOperationException("轴 " + ax + "：速度不能为负数。");
                string e = (i.UseBinding ? MotionBinding.CheckKey(i.BindKey, "轴 " + ax + " 位置绑定键") : null)
                           ?? IoStepRunner.Check(i.Before, "轴 " + ax + " 前置IO") ?? IoStepRunner.Check(i.After, "轴 " + ax + " 后置IO");
                if (e != null) throw new InvalidOperationException(e);
            }
            var groups = items.GroupBy(x => x.Priority).OrderBy(g => g.Key).Select(g => g.ToList()).ToList();
            foreach (var g in groups)
            {
                var dup = g.GroupBy(x => x.Axis.Trim(), StringComparer.OrdinalIgnoreCase).FirstOrDefault(x => x.Count() > 1);
                if (dup != null) throw new InvalidOperationException("同一优先级 " + g[0].Priority + " 内轴 " + dup.Key + " 重复。");
            }
            return groups;
        }

        protected override string Check(MultiAxisData d)
        { try { Plan(d); return null; } catch (InvalidOperationException ex) { return ex.Message; } }

        protected override async Task RunAsync(MultiAxisData d, IRunContext ctx, CancellationToken ct)
        {
            var groups = Plan(d);
            var motion = ctx.Get<IMotionService>(); 
            var gate = ctx.Get<IActionGateway>(); 
            var data = ctx.Get<IDataContainer>();

            foreach (var g in groups)
            {
                ct.ThrowIfCancellationRequested();
                // 整组先解析位置：读不到绑定时，本组任何 IO 和运动都不会发生；不改任务数据
                var targets = g.Select(i => new { Item = i, Pos = i.UseBinding ? MotionBinding.Read(data, i.BindKey.Trim()) : i.Position }).ToList();
                ctx.Log("多轴 P" + g[0].Priority + "：" + string.Join(",", g.Select(i => i.Axis.Trim())));

                var work = targets.Select(t =>
                {
                    var it = t.Item; string axis = it.Axis.Trim(); double pos = t.Pos;
                    bool rel = !it.IsAbsolute; double? vel = it.Velocity > 0 ? it.Velocity : (double?)null;
                    return (Func<CancellationToken, Task>)(async c =>
                    {
                        await IoStepRunner.RunAsync(it.Before, motion, gate, c);
                        await gate.RunAutoAsync(rel ? "MOVE_REL" : "MOVE_ABS", axis, () => motion.MoveAsync(axis, pos, rel, vel, c));
                        await IoStepRunner.RunAsync(it.After, motion, gate, c);
                    });
                }).ToList();
                await ParallelRun.AllAsync(work, ct);             // 一根失败其余立即停
            }
        }

        private static string ToScript(List<List<MultiAxisItem>> groups)
        {
            var lines = new List<string>();
            foreach (var g in groups)
            {
                foreach (var i in g) IoStepScript.Append(lines, i.Before, "轴 " + i.Axis + " 前置IO");
                if (g.Count == 1)
                    lines.Add(MotionScript.Move(g[0].Axis, !g[0].IsAbsolute, MotionScript.Pos(g[0].UseBinding, g[0].BindKey, g[0].Position), g[0].Velocity));
                else
                {
                    if (g.Any(i => i.Axis.IndexOfAny(new[] { ':', ';' }) >= 0)) throw new InvalidOperationException("轴名不能包含 : 或 ;");
                    lines.Add(ScriptText.Line("MOVE_MULTI", ScriptText.Quoted(string.Join(";", g.Select(Field)))));
                }
                foreach (var i in g) IoStepScript.Append(lines, i.After, "轴 " + i.Axis + " 后置IO");
            }
            return string.Join("\r\n", lines);
        }

        private static string Field(MultiAxisItem i)
        {
            string s = i.Axis.Trim() + ":" + MotionScript.Pos(i.UseBinding, i.BindKey, i.Position) + ":" + (i.Velocity > 0 ? ScriptText.Num(i.Velocity) : "") + ":" + (i.IsAbsolute ? "" : "R");
            return s.TrimEnd(':');
        }

        protected override string Describe(MultiAxisData d)
        {
            var en = d.Items.Where(x => x != null && x.Enabled).ToList();
            return en.Count == 0 ? "（无启用动作）" : en.Select(x => x.Priority).Distinct().Count() + " 组 / " + en.Count + " 个轴动作";
        }
    }
}
