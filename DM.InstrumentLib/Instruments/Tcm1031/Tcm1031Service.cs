using DM.InstrumentLib.Core;
using Prism.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.Tcm1031
{
    public sealed class Tcm1031Service : InstrumentServiceBase, ITcm1031Service
    {
        private readonly Tcm1031Driver _driver = new Tcm1031Driver();

        public Tcm1031Service(string id, string resource, IInstrumentInterlock interlock = null)
            : base(id, resource, interlock)
        {
            PollMsOnConnect = 200;          // ★ 循环采集在这里开启
        }

        public override string InstrumentName => "TCM1031 温控器";

        protected override bool ConnectDriver(string resourceName) => _driver.Connect(resourceName);
        protected override void DisconnectDriver() => _driver.Disconnect();

        /// <summary>★ 轮询体：每 200ms 读一次温度。读到 NaN 就跳过（保留上次值）。</summary>
        protected override void PollTick()
        {
            if (!IsConnected) return;

            double t = _driver.ReadTemp();
            if (!double.IsNaN(t)) CurrentTemp = t;
        }

        protected override void OnPollError(Exception ex)
        {
            // 串口异常：基类已捕获，这里只记失败次数，不改变 IsConnected
            PollFailures++;
        }

        public int PollFailures { get; private set; }

        private bool _isRunning;
        public bool IsRunning { get => _isRunning; private set => SetProperty(ref _isRunning, value); }

        private double _currentTemp;
        public double CurrentTemp { get => _currentTemp; private set => SetProperty(ref _currentTemp, value); }

        private double _targetTemp = 25;
        public double TargetTemp { get => _targetTemp; private set => SetProperty(ref _targetTemp, value); }

        public override async Task<bool> OpenAsync(string resourceName)
        {
            bool ok = await base.OpenAsync(resourceName);
            if (ok)
            {
                try { TargetTemp = await Task.Run(() => _driver.GetTargetTemp()); } catch (Exception) { }
            }
            return ok;
        }

        public override async Task CloseAsync()
        {
            if (IsConnected && IsRunning)
            {
                try { await Task.Run(() => _driver.Stop()); } catch (Exception) { }
                IsRunning = false;
            }

            await base.CloseAsync();
            CurrentTemp = 0;
        }

        public async Task StartTempControlAsync()
        {
            if (!IsConnected) throw new InvalidOperationException("温控器未连接");
            await Task.Run(() => _driver.Start());
            IsRunning = true;
        }

        public async Task StopTempControlAsync()
        {
            if (!IsConnected) throw new InvalidOperationException("温控器未连接");
            await Task.Run(() => _driver.Stop());
            IsRunning = false;
        }

        public async Task SetTargetTempAsync(double value)
        {
            if (!IsConnected) throw new InvalidOperationException("温控器未连接");

            if (value < 0) value = 0;
            if (value > 120) value = 120;

            await Task.Run(() => _driver.SetTemp(value));
            TargetTemp = value;
        }

        public override void Dispose()
        {
            base.Dispose();
            try { _driver.Dispose(); } catch (Exception) { }
        }
    }
}
