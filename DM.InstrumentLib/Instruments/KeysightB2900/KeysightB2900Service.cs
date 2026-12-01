using DM.InstrumentLib.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.KeysightB2900
{
    public sealed class KeysightB2900Service : InstrumentServiceBase, IKeysightB2900Service
    {
        private readonly KeysightB2900Driver _driver = new KeysightB2900Driver();

        public KeysightB2900Service(string id, string resource, IInstrumentInterlock interlock = null)
            : base(id, resource, interlock) { }

        public override string InstrumentName => "Keysight B2900 源表";

        protected override bool ConnectDriver(string resourceName) { return _driver.Connect(resourceName); }
        protected override void DisconnectDriver() { _driver.Disconnect(); }
        protected override void PollTick()
        {
            var (v, i) = _driver.MeasureOnce();
            CurrentVoltage = v;
            CurrentAmperage = i;
        }

        private string _deviceIdn = "未连接";
        public string DeviceIdn { get => _deviceIdn; private set => SetProperty(ref _deviceIdn, value); }

        private SourceMode _currentMode = SourceMode.Voltage;
        public SourceMode CurrentMode { get => _currentMode; private set => SetProperty(ref _currentMode, value); }

        private double _currentVoltage;
        public double CurrentVoltage { get => _currentVoltage; private set => SetProperty(ref _currentVoltage, value); }

        private double _currentAmperage;
        public double CurrentAmperage { get => _currentAmperage; private set => SetProperty(ref _currentAmperage, value); }

        private bool _isOutputOn;
        public bool IsOutputOn { get => _isOutputOn; private set => SetProperty(ref _isOutputOn, value); }

        public override async Task<bool> OpenAsync(string resourceName)
        {
            bool ok = await base.OpenAsync(resourceName);
            if (ok)
            {
                DeviceIdn = await Task.Run(() => _driver.GetIdn());
                IsOutputOn = await Task.Run(() => _driver.GetOutputState());
            }
            return ok;
        }

        public override async Task CloseAsync()
        {
            if (IsConnected && IsOutputOn) await SetOutputAsync(false);
            await base.CloseAsync();
            DeviceIdn = "未连接";
            CurrentVoltage = 0;
            CurrentAmperage = 0;
        }

        public async Task SetModeAsync(SourceMode mode)
        {
            if (!IsConnected) throw new InvalidOperationException("仪表未连接");
            await Task.Run(() => _driver.SetSourceMode(mode));
            CurrentMode = mode;
        }

        public async Task SetSourceAsync(double targetValue, double complianceLimit)
        {
            if (!IsConnected) throw new InvalidOperationException("仪表未连接");
            await Task.Run(() => _driver.SetSourceOutput(CurrentMode, targetValue, complianceLimit));
        }

        public async Task SetOutputAsync(bool isOn)
        {
            if (!IsConnected) throw new InvalidOperationException("仪表未连接");

            if (isOn && EnableInterlock && Interlock != null)
            {
                if (!await Interlock.OnBeforeActionAsync(this, "OutputOn"))
                    throw new InvalidOperationException("联动联锁阻止了输出开启");
            }

            await Task.Run(() => _driver.SetOutputState(isOn));
            IsOutputOn = isOn;

            if (EnableInterlock && Interlock != null)
                await ExecuteInterlockSafeAsync(() => Interlock.OnAfterActionAsync(this, isOn ? "OutputOn" : "OutputOff"));
        }

        public async Task<(double Voltage, double Current)> MeasureOnceAsync()
        {
            if (!IsConnected) throw new InvalidOperationException("仪表未连接");
            var res = await Task.Run(() => _driver.MeasureOnce());
            CurrentVoltage = res.Voltage;
            CurrentAmperage = res.Current;
            return res;
        }

        public override void Dispose()
        {
            base.Dispose();
            try { _driver.Dispose(); } catch (Exception) { }
        }
    }
}
