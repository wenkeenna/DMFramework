using DM.Core.Actions;
using DM.Motion.Services;
using DM.Scripting;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Motion.Tasks
{
    public enum IoStepKind { SetOut, WaitIn, Delay }

    /// <summary>一条 IO 动作：写输出 → 延时 → 可选等待输入。</summary>
    public sealed class IoStep : BindableBase
    {
        private bool _enabled = true, _value = true, _check, _expect = true, _continue;
        private string _out = "", _in = "", _desc = "";
        private int _delay, _timeout = 5000;

        public bool Enabled { get { return _enabled; } set { SetProperty(ref _enabled, value); } }
        public string OutputKey { get { return _out; } set { SetProperty(ref _out, value ?? ""); } }
        public bool Value { get { return _value; } set { SetProperty(ref _value, value); } }
        public int DelayMs { get { return _delay; } set { SetProperty(ref _delay, value); } }          // 写后延时
        public bool CheckInput { get { return _check; } set { SetProperty(ref _check, value); } }
        public string InputKey { get { return _in; } set { SetProperty(ref _in, value ?? ""); } }
        public bool Expected { get { return _expect; } set { SetProperty(ref _expect, value); } }
        public int TimeoutMs { get { return _timeout; } set { SetProperty(ref _timeout, value); } }    // 等待输入超时，0=一直等
        public bool ContinueOnError { get { return _continue; } set { SetProperty(ref _continue, value); } }
        public string Description { get { return _desc; } set { SetProperty(ref _desc, value ?? ""); } }

        public string Summary => (OutputKey.Length == 0 ? "（未选输出）" : OutputKey + "=" + (Value ? "开" : "关"))
                                 + (DelayMs > 0 ? "  延时" + DelayMs + "ms" : "")
                                 + (CheckInput ? "  等待" + InputKey + "=" + (Expected ? 1 : 0) : "");



        public IoStep Clone()
        {
            return new IoStep
            {
                Enabled = Enabled,
                OutputKey = OutputKey,
                Value = Value,
                DelayMs = DelayMs,
                CheckInput = CheckInput,
                InputKey = InputKey,
                Expected = Expected,
                TimeoutMs = TimeoutMs,
                ContinueOnError = ContinueOnError,
                Description = Description
            };
        }
    }






    /// <summary>仅用于"转换为脚本任务"：把 IO 步骤写成脚本行。</summary>
    public static class IoStepScript
    {
        public static int CountEnabled(IEnumerable<IoStep> s) { return s == null ? 0 : s.Count(x => x != null && x.Enabled); }

        public static void Append(List<string> lines, IEnumerable<IoStep> steps, string owner)
        {
            if (steps == null) return;
            foreach (IoStep s in steps)
            {
                if (s == null || !s.Enabled) continue;
                if (s.ContinueOnError) throw new InvalidOperationException(owner + "：脚本不支持“失败继续”，请先取消该选项。");
                if (string.IsNullOrWhiteSpace(s.OutputKey)) throw new InvalidOperationException(owner + "：存在未选输出点的 IO 动作。");
                lines.Add(ScriptText.Line("SET_OUT", ScriptText.Tok(s.OutputKey), ScriptText.OnOff(s.Value)));
                if (s.DelayMs > 0) lines.Add(ScriptText.Line("DELAY", ScriptText.Num(s.DelayMs)));
                if (s.CheckInput)
                {
                    if (string.IsNullOrWhiteSpace(s.InputKey)) throw new InvalidOperationException(owner + "：启用了输入校验但未选输入点。");
                    lines.Add(ScriptText.Line("WAIT_IN", ScriptText.Tok(s.InputKey), ScriptText.OnOff(s.Expected), ScriptText.Num(s.TimeoutMs)));
                }
            }
        }
    }

    public static class IoStepRunner
    {
        public static string Check(IEnumerable<IoStep> steps, string owner)
        {
            if (steps == null) return null;
            int i = 0;
            foreach (IoStep s in steps)
            {
                i++;
                if (s == null || !s.Enabled) continue;
                string w = owner + " 第 " + i + " 项：";
                if (string.IsNullOrWhiteSpace(s.OutputKey)) return w + "未选择输出点。";
                if (s.DelayMs < 0) return w + "延时不能小于 0。";
                if (s.CheckInput && string.IsNullOrWhiteSpace(s.InputKey)) return w + "启用了输入校验，但未选择输入点。";
                if (s.CheckInput && s.TimeoutMs < 0) return w + "等待超时不能为负数。";
            }
            return null;
        }

        public static async Task RunAsync(IEnumerable<IoStep> steps, IMotionService motion, IActionGateway gate, CancellationToken ct, Action<string> log = null)
        {
            if (steps == null) return;
            foreach (IoStep s in steps.Where(x => x != null && x.Enabled).ToList())
            {
                ct.ThrowIfCancellationRequested();
                string key = s.OutputKey.Trim(); bool v = s.Value;
                try
                {
                    await gate.RunAutoAsync("SET_OUT", key, () => { motion.SetOutput(key, v); return Task.CompletedTask; });
                    if (s.DelayMs > 0) await Task.Delay(s.DelayMs, ct);
                    if (s.CheckInput) await motion.WaitInputAsync(s.InputKey.Trim(), s.Expected, s.TimeoutMs, ct);
                }
                catch (OperationCanceledException) { throw; }
                catch (Exception ex) when (s.ContinueOnError)
                { log?.Invoke("IO 动作失败已忽略（" + key + "）：" + ex.Message); }       // 与旧版一致，但一定留日志
            }
        }


    }

}
