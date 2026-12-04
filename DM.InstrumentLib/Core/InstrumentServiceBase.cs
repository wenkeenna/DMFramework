using DM.Core.Devices;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Core
{
    /// <summary>
    /// 仪器服务基类：封装连接、断开、轮询、联锁。
    /// 驱动由子类自己持有（无驱动接口、无泛型）。
    /// </summary>
    public abstract class InstrumentServiceBase : BindableBase, IInstrumentService
    {
        protected readonly IInstrumentInterlock Interlock;

        private CancellationTokenSource _pollCts;
        private Task _pollTask;
        private int _isInterlocking;

        protected InstrumentServiceBase(string id, string resource, IInstrumentInterlock interlock = null)
        {
            if (string.IsNullOrWhiteSpace(id))
                throw new ArgumentException("仪器实例 Id 不能为空", nameof(id));

            Id = id.Trim();
            ResourceName = resource ?? "";
            Interlock = interlock;
        }

        public string Id { get; }

        /// <summary>★ 设备中心的键，必须唯一（SMU_A / SMU_B）。</summary>
        public string Name => Id;

        public abstract string InstrumentName { get; }

        /// <summary>连接地址（项目在构造时传入）。</summary>
        protected string ResourceName { get; }

        /// <summary>连接地址（界面显示用）。</summary>
        public string Resource => ResourceName;

        /// <summary>连接成功后自动轮询的间隔；0 = 不自动轮询。</summary>
        public int PollMsOnConnect { get; set; } = 200;

        // ───── 子类实现这三个 ─────
        protected abstract bool ConnectDriver(string resourceName);
        protected abstract void DisconnectDriver();
        protected abstract void PollTick();

        // ───── IDeviceSession（设备中心自动调用）─────
        async Task IDeviceSession.ConnectAsync(CancellationToken ct)
        {
            if (!await OpenAsync(ResourceName))
                throw new InvalidOperationException(Id + " 连接失败：" + ResourceName);

            if (PollMsOnConnect > 0) StartPolling(PollMsOnConnect);
        }

        async Task IDeviceSession.DisconnectAsync()
        {
            await CloseAsync();
        }

        // ───── 状态 ─────
        private bool _isConnected;
        public bool IsConnected
        {
            get => _isConnected;
            protected set => SetProperty(ref _isConnected, value);
        }

        private bool _isPolling;
        public bool IsPolling
        {
            get => _isPolling;
            protected set => SetProperty(ref _isPolling, value);
        }

        private bool _enableInterlock = true;
        public bool EnableInterlock
        {
            get => _enableInterlock;
            set => SetProperty(ref _enableInterlock, value);
        }

        // ───── 连接 / 断开 ─────
        public virtual async Task<bool> OpenAsync(string resourceName)
        {
            if (IsConnected) return true;

            bool success = await Task.Run(() => ConnectDriver(resourceName));
            IsConnected = success;

            if (success && EnableInterlock && Interlock != null)
                await ExecuteInterlockSafeAsync(() => Interlock.OnOpenedAsync(this));

            return success;
        }

        public virtual async Task CloseAsync()
        {
            await StopPollingAsync();

            if (IsConnected && EnableInterlock && Interlock != null)
                await ExecuteInterlockSafeAsync(() => Interlock.OnClosingAsync(this));

            await Task.Run(() => DisconnectDriver());
            IsConnected = false;
        }

        // ───── 轮询 ─────
        public void StartPolling(int intervalMs = 200)
        {
            if (!IsConnected || IsPolling) return;
            if (intervalMs <= 0) intervalMs = 200;

            _pollCts = new CancellationTokenSource();
            var token = _pollCts.Token;
            IsPolling = true;

            _pollTask = Task.Run(async () =>
            {
                while (!token.IsCancellationRequested)
                {
                    try
                    {
                        PollTick();
                        await Task.Delay(intervalMs, token);
                    }
                    catch (OperationCanceledException) { break; }
                    catch (Exception ex) { OnPollError(ex); }
                }
                IsPolling = false;
            }, token);
        }

        public async Task StopPollingAsync()
        {
            if (_pollCts == null) return;
            _pollCts.Cancel();
            if (_pollTask != null) await _pollTask;
            _pollCts.Dispose();
            _pollCts = null;
            IsPolling = false;
        }

        protected virtual void OnPollError(Exception ex) { }

        protected async Task ExecuteInterlockSafeAsync(Func<Task> action)
        {
            if (Interlocked.CompareExchange(ref _isInterlocking, 1, 0) != 0) return;
            try { await action(); }
            finally { Interlocked.Exchange(ref _isInterlocking, 0); }
        }

        public virtual void Dispose()
        {
            try { _pollCts?.Cancel(); } catch (Exception) { }
            try { _pollCts?.Dispose(); } catch (Exception) { }
        }
    }
}
