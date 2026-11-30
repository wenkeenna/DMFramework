using DM.Core.Actions;
using DM.Core.Data;
using DM.Core.Licensing;
using DM.Engine.Common;
using DM.Motion.Services;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Motion.Sequence
{
    public enum StepKind { Home, MoveAbs, SetOut, WaitIn, Delay }

    public sealed class SeqStep
    {
        public StepKind Kind { get; set; }
        public string Name { get; set; }          // 轴名或 IO 名
        public double Value { get; set; }         // MoveAbs 位置；Delay 毫秒
        public string BindKey { get; set; }       // MoveAbs：位置取自参数 Root.Child，优先于 Value
        public double Speed { get; set; }         // 0 = 轴默认速度
        public bool On { get; set; } = true;      // SetOut/WaitIn 的目标值
        public int TimeoutMs { get; set; } = 5000;// WaitIn 超时，0 = 一直等
        public string Text { get; set; }          // 进度描述
    }

    public sealed class SeqStage
    {
        public string Title { get; set; }
        public List<SeqStep> Steps { get; } = new List<SeqStep>();   // 阶段内并行
    }

    public sealed class SequenceDef
    {
        public SequenceDef(string name) { Name = name; }
        public string Name { get; }
        public List<SeqStage> Stages { get; } = new List<SeqStage>();
    }

    /// <summary>项目写一个类，Build 里用 SequenceBuilder 声明流程。</summary>
    public interface ISequenceProfile { IReadOnlyList<SequenceDef> Build(); }

    /// <summary>流式声明：Seq("Home").Stage("先回Z").Home("Z").Home("Cam").Stage(...)</summary>
    public sealed class SequenceBuilder
    {
        private readonly List<SequenceDef> _defs = new List<SequenceDef>();
        private SequenceDef _cur; 
        private SeqStage _stage;

        public SequenceBuilder Seq(string name) 
        { 
            _cur = new SequenceDef(name); 
            _defs.Add(_cur); 
            _stage = null; 
            return this; 
        }
        public SequenceBuilder Stage(string title) 
        { 
            _stage = new SeqStage { Title = title }; 
            _cur.Stages.Add(_stage); 
            return this; 
        }
        public SequenceBuilder Home(string axis, string text = null) 
        { 
            return Add(new SeqStep { Kind = StepKind.Home, Name = axis, Text = text ?? axis + " 回零" }); 
        }
        public SequenceBuilder Move(string axis, double pos, double speed = 0, string text = null)
        { 
            return Add(new SeqStep { Kind = StepKind.MoveAbs, Name = axis, Value = pos, Speed = speed, Text = text ?? axis + " 移动" }); 
        }
        public SequenceBuilder MoveTo(string axis, string bindKey, double speed = 0, string text = null)
        { 
            return Add(new SeqStep { Kind = StepKind.MoveAbs, Name = axis, BindKey = bindKey, Speed = speed, Text = text ?? axis + " 移动到 " + bindKey }); 
        }
        public SequenceBuilder Out(string io, bool on, string text = null) 
        { 
            return Add(new SeqStep { Kind = StepKind.SetOut, Name = io, On = on, Text = text ?? io + (on ? " 开" : " 关") }); 
        }
        public SequenceBuilder WaitIn(string io, bool on = true, int timeoutMs = 5000, string text = null)
        { 
            return Add(new SeqStep { Kind = StepKind.WaitIn, Name = io, On = on, TimeoutMs = timeoutMs, Text = text ?? "等待 " + io }); 
        }
        public SequenceBuilder Delay(int ms) 
        { 
            return Add(new SeqStep { Kind = StepKind.Delay, Value = ms, Text = "延时 " + ms + "ms" }); 
        }
        public IReadOnlyList<SequenceDef> Done() 
        { 
            return _defs; 
        }

        private SequenceBuilder Add(SeqStep s)
        {
            if (_cur == null) throw new InvalidOperationException("先调用 Seq(名称)。");
            if (_stage == null) Stage("默认");
            _stage.Steps.Add(s); return this;
        }
    }

    public interface ISequenceService
    {
        IReadOnlyList<string> Names { get; }
        bool IsRunning { get; }
        event Action<string, string> Progress;        // 流程名, 当前描述
        /// <summary>运行前校验，返回所有问题（空 = 通过）。</summary>
        IReadOnlyList<string> Validate(string name);
        Task RunAsync(string name, CancellationToken ct);
    }

    public sealed class SequenceService : ISequenceService
    {
        private readonly Dictionary<string, SequenceDef> _defs;
        private readonly IMotionService _motion;
        private readonly IActionGateway _gate;
        private readonly IDataContainer _data;
        private readonly ILicenseService _lic;
        private int _running;

        public SequenceService(ISequenceProfile profile, IMotionService motion, IActionGateway gate, IDataContainer data, ILicenseService lic)
        {
            _motion = motion; 
            _gate = gate; 
            _data = data;
            _defs = profile.Build().ToDictionary(d => d.Name, StringComparer.OrdinalIgnoreCase);
            _lic = lic;
        }

        public IReadOnlyList<string> Names => _defs.Keys.ToList();
        public bool IsRunning => Volatile.Read(ref _running) != 0;

        public event Action<string, string> Progress;

        public IReadOnlyList<string> Validate(string name)
        {
            var errs = new List<string>();
            SequenceDef d;
            if (!_defs.TryGetValue(name ?? "", out d)) 
            { 
                errs.Add("未定义的流程：" + name); 
                return errs; 
            }

            var axes = new HashSet<string>(_motion.Axes.Select(a => a.Name), StringComparer.OrdinalIgnoreCase);
            var ins = new HashSet<string>(_motion.Inputs.Select(i => i.Name), StringComparer.OrdinalIgnoreCase);
            var outs = new HashSet<string>(_motion.Outputs.Select(o => o.Name), StringComparer.OrdinalIgnoreCase);

            foreach (SeqStage st in d.Stages)
            {
                var dup = st.Steps.Where(s => s.Kind == StepKind.Home || s.Kind == StepKind.MoveAbs)
                                  .GroupBy(s => s.Name, StringComparer.OrdinalIgnoreCase).FirstOrDefault(g => g.Count() > 1);

                if (dup != null) 
                    errs.Add("阶段“" + st.Title + "”里轴 " + dup.Key + " 出现多次（同阶段并行，同轴不能同时两个动作）。");

                foreach (SeqStep s in st.Steps)
                {
                    string where = "阶段“" + st.Title + "”：";
                    switch (s.Kind)
                    {
                        case StepKind.Home: if (!axes.Contains(s.Name ?? "")) errs.Add(where + "未定义的轴 " + s.Name); break;
                        case StepKind.MoveAbs:
                            if (!axes.Contains(s.Name ?? "")) errs.Add(where + "未定义的轴 " + s.Name);
                            if (!string.IsNullOrEmpty(s.BindKey) && !_data.Contains(s.BindKey)) errs.Add(where + "参数不存在 " + s.BindKey);
                            break;
                        case StepKind.SetOut: if (!outs.Contains(s.Name ?? "")) errs.Add(where + "未定义的输出 " + s.Name); break;
                        case StepKind.WaitIn: if (!ins.Contains(s.Name ?? "")) errs.Add(where + "未定义的输入 " + s.Name); break;
                        case StepKind.Delay: if (s.Value <= 0) errs.Add(where + "延时必须大于 0"); break;
                    }
                }
            }
            return errs;
        }

        public async Task RunAsync(string name, CancellationToken ct)
        {
            _lic.Require();

            var errs = Validate(name);
            if (errs.Count > 0) throw new InvalidOperationException("流程“" + name + "”配置有误：\n" + string.Join("\n", errs));
            if (Interlocked.Exchange(ref _running, 1) != 0) throw new InvalidOperationException("已有流程在运行。");
            try
            {
                SequenceDef d = _defs[name];
                await _gate.RunAutoAsync("SEQ:" + d.Name, d.Name, async () =>
                {
                    foreach (SeqStage st in d.Stages)
                    {
                        ct.ThrowIfCancellationRequested();
                        Progress?.Invoke(d.Name, st.Title);
                        var work = st.Steps.Select(s => (Func<CancellationToken, Task>)(t => Exec(s, t))).ToList();
                        await ParallelRun.AllAsync(work, ct);             // 阶段内并行；一个失败其余立即取消
                    }
                });
                Progress?.Invoke(d.Name, "完成");
            }
            finally { Interlocked.Exchange(ref _running, 0); }
        }

        private async Task Exec(SeqStep s, CancellationToken ct)
        {
            Progress?.Invoke("", s.Text);
            switch (s.Kind)
            {
                case StepKind.Home: await _motion.HomeAsync(s.Name, ct); break;
                case StepKind.MoveAbs:
                    double pos = s.Value;
                    if (!string.IsNullOrEmpty(s.BindKey) && !_data.TryGet<double>(s.BindKey, out pos))
                        throw new InvalidOperationException("读取参数失败：" + s.BindKey);
                    await _motion.MoveAsync(s.Name, pos, false, s.Speed > 0 ? s.Speed : (double?)null, ct); break;
                case StepKind.SetOut: _motion.SetOutput(s.Name, s.On); break;
                case StepKind.WaitIn: await _motion.WaitInputAsync(s.Name, s.On, s.TimeoutMs, ct); break;
                case StepKind.Delay: await Task.Delay((int)s.Value, ct); break;
            }
        }
    }
}
