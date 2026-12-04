using DM.Core.Devices;
using DM.Core.Logging;
using DM.Core.Vision;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using VM.Core;

namespace DM.Vision.VisionMaster
{
    public sealed class VisionMasterSolution : IVisionSolution, IVisionModuleHost, IDeviceSession
    {
        private readonly VisionMasterOptions _opt;
        private readonly IAppLogger _log;
        private VmSolution _vm;
        private bool _loaded;

        public VisionMasterSolution(VisionMasterOptions opt, IAppLogger log)   // ★
        {
            _opt = opt;
            _log = log;
        }

        public string SolutionPath => _opt.SolutionPath;
        public string SolutionName => _opt.SolutionName;
        public bool IsLoaded => _loaded;

        public string Name => "Vision";

        public async Task ConnectAsync(CancellationToken ct) 
        {
            //if (!await LoadAsync(ct)) throw new InvalidOperationException("视觉方案加载失败"); 
            if (!await LoadAsync(ct))
                _log.Warn("视觉方案加载失败，标定功能不可用：" + SolutionPath + SolutionName);
        }
        public Task DisconnectAsync() => CloseAsync();


        public async Task<bool> LoadAsync(CancellationToken ct)
        {
            if (_loaded) return true;

            try
            {
                _vm = VmSolution.Instance;

                string path = Path.Combine(_opt.SolutionPath, _opt.SolutionName);

                await Task.Run(() => VmSolution.Load(path, ""), ct);

                _loaded = true;
                return true;
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                _loaded = false;
                _log.Error("视觉方案加载失败：" + Path.Combine(_opt.SolutionPath, _opt.SolutionName), ex);
                return false;
            }
        }

        public async Task SaveAsync(CancellationToken ct)
        {
            if (!_loaded) return;
            await Task.Run(() => VmSolution.Save(), ct);
        }

        public async Task CloseAsync()
        {
            if (!_loaded) return;

            try
            {
                // 先停所有连续运行
                foreach (string name in GetProcessNames())
                {
                    if (_vm[name] is VmProcedure p) p.ContinuousRunEnable = false;
                }

                await Task.Run(() =>
                {
                    _vm.CloseSolution();
                    _vm.Dispose();
                });
            }
            catch (Exception) { }
            finally { _loaded = false; }
        }

        public IReadOnlyList<string> GetProcessNames()
        {
            if (!_loaded) return new string[0];

            try
            {
                ProcessInfoList list = _vm.GetAllProcedureList();
                var names = new List<string>();

                if (list.astProcessInfo != null)
                {
                    foreach (ProcessInfo info in list.astProcessInfo)
                    {
                        if (string.IsNullOrEmpty(info.strProcessName)) continue;
                        names.Add(info.strProcessName);
                    }
                }

                return names;
            }
            catch (Exception)
            {
                return new string[0];
            }
        }

        public async Task<VisionResult> RunAsync(string processName, CancellationToken ct)
        {
            var sw = System.Diagnostics.Stopwatch.StartNew();

            if (!_loaded) return VisionResult.Fail("视觉方案未加载。");
            if (string.IsNullOrWhiteSpace(processName)) return VisionResult.Fail("流程名为空。");

            VisionProcessMap map = _opt.FindProcess(processName);

            try
            {
                var procedure = _vm[processName] as VmProcedure;
                if (procedure == null) return VisionResult.Fail("流程不存在：" + processName);

                // ───── 1. 执行并等待完成 ─────
                var done = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
                Action<object, EventArgs> onFinish = (s, e) => done.TrySetResult(true);

                try
                {
                    procedure.Run();

                    Task finished = await Task.WhenAny(done.Task, Task.Delay(map.TimeoutMs, ct));
                    if (finished != done.Task)
                    {
                        ct.ThrowIfCancellationRequested();
                        return VisionResult.Fail("视觉执行超时（" + map.TimeoutMs + "ms）。");
                    }
                }
                finally { }

                // ───── 2. 先判状态 ─────
                int? status = null;

                if (!string.IsNullOrWhiteSpace(map.StatusOutput))
                {
                    status = ReadInt(procedure, map.StatusOutput);

                    if (status != map.OkValue)
                    {
                        sw.Stop();
                        return new VisionResult
                        {
                            Succeeded = false,
                            StatusCode = status,
                            ElapsedMs = sw.Elapsed.TotalMilliseconds,
                            Error = "视觉状态异常（" + map.StatusOutput + " = " + status +
                                    "，期望 " + map.OkValue + "）。"
                        };
                    }
                }

                // ───── 3. 状态 OK 才取坐标 ─────
                double x = ReadDouble(procedure, map.XOutput);
                double y = ReadDouble(procedure, map.YOutput);
                double angle = ReadDouble(procedure, map.AngleOutput);

                sw.Stop();

                return new VisionResult
                {
                    Succeeded = true,
                    StatusCode = status,
                    ElapsedMs = sw.Elapsed.TotalMilliseconds,
                    Targets = new[] { new VisionTarget { X = x, Y = y, Angle = angle } }
                };
            }
            catch (OperationCanceledException) { throw; }
            catch (Exception ex)
            {
                return VisionResult.Fail(ex.Message);
            }
        }

        public async Task<bool> SetRealtimeEnabledAsync(bool enabled, CancellationToken ct)
        {
            if (!_loaded) return false;

            try
            {
                var p = _vm[_opt.RealtimeProcessName] as VmProcedure;
                if (p == null) return false;

                await Task.Run(() =>
                {
                    p.ContinuousRunEnable = enabled;
                    if (enabled) p.Run();
                }, ct);

                return true;
            }
            catch (Exception) { return false; }
        }

        private static double ReadDouble(VmProcedure p, string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return 0;

            object v = p.ModuResult.GetOutputFloat(name);
            return v == null ? 0 : Convert.ToDouble(v);
        }

        private static int ReadInt(VmProcedure p, string name)
        {
            object v = p.ModuResult.GetOutputInt(name);
            return v == null ? int.MinValue : Convert.ToInt32(v);
        }

        public void Dispose() { CloseAsync().GetAwaiter().GetResult(); }


        object IVisionModuleHost.GetProcessModule(string processName)
        {
            if (!_loaded || string.IsNullOrWhiteSpace(processName)) return null;
            return _vm[processName] as VmProcedure;
        }

        object IVisionModuleHost.RealtimeModule
        {
            get
            {
                if (!_loaded) return null;
                return _vm[_opt.RealtimeProcessName] as VmProcedure;
            }
        }


    }

    public sealed class VisionMasterOptions
    {
        public string SolutionPath { get; set; } = "D:\\DMData\\CustomerX\\VisionSolution";
        public string SolutionName { get; set; } = "HKVision.sol";
        public string RealtimeProcessName { get; set; } = "RealTime";
        public List<VisionProcessMap> Processes { get; set; } = new List<VisionProcessMap>();

        public VisionProcessMap FindProcess(string name)
        {
            foreach (var p in Processes)
                if (string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase)) return p;

            return new VisionProcessMap { Name = name };
        }
    }
}
