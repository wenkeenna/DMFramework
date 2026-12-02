using DM.InstrumentLib.Core;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.Keithley2400
{
    public class Keithley2400ViewModel : BindableBase
    {
        public IKeithley2400Service Smu { get; }
        public IReadOnlyList<SourceMode> AvailableModes { get; } = new[] { SourceMode.Voltage, SourceMode.Current };

        private string _resourceAddress = "COM4:9600";
        public string ResourceAddress { get => _resourceAddress; set => SetProperty(ref _resourceAddress, value); }

        private SourceMode _selectedMode = SourceMode.Voltage;
        public SourceMode SelectedMode { get => _selectedMode; set => SetProperty(ref _selectedMode, value); }

        private double _targetValue = 5.0;
        public double TargetValue { get => _targetValue; set => SetProperty(ref _targetValue, value); }

        private double _complianceLimit = 0.1;
        public double ComplianceLimit { get => _complianceLimit; set => SetProperty(ref _complianceLimit, value); }

        private string _statusMessage = "Keithley 2400 就绪";
        public string StatusMessage { get => _statusMessage; set => SetProperty(ref _statusMessage, value); }

        public DelegateCommand ConnectCommand { get; }
        public DelegateCommand DisconnectCommand { get; }
        public DelegateCommand ApplyAndOutputCommand { get; }
        public DelegateCommand OutputOffCommand { get; }
        public DelegateCommand TogglePollingCommand { get; }
        public DelegateCommand<bool?> ToggleFourWireCommand { get; }

        public Keithley2400ViewModel(IKeithley2400Service smuService)
        {
            Smu = smuService;

            ConnectCommand = new DelegateCommand(async () => await RunSafeAsync(async () =>
            {
                bool ok = await Smu.OpenAsync(ResourceAddress);
                StatusMessage = ok ? $"已连接: {Smu.DeviceIdn}" : "连接失败";
            }));

            DisconnectCommand = new DelegateCommand(async () => await RunSafeAsync(async () =>
            {
                await Smu.CloseAsync();
                StatusMessage = "已断开";
            }));

            ApplyAndOutputCommand = new DelegateCommand(async () => await RunSafeAsync(async () =>
            {
                await Smu.SetModeAsync(SelectedMode);
                await Smu.SetSourceAsync(TargetValue, ComplianceLimit);
                await Smu.SetOutputAsync(true);
                StatusMessage = $"已输出 {SelectedMode}: {TargetValue}, 限制: {ComplianceLimit}";
            }));

            OutputOffCommand = new DelegateCommand(async () => await RunSafeAsync(async () =>
            {
                await Smu.SetOutputAsync(false);
                StatusMessage = "已关闭输出";
            }));

            TogglePollingCommand = new DelegateCommand(async () => await RunSafeAsync(async () =>
            {
                if (Smu.IsPolling) { await Smu.StopPollingAsync(); StatusMessage = "已停止采集"; }
                else { Smu.StartPolling(200); StatusMessage = "循环采集中 (200ms)..."; }
            }));

            ToggleFourWireCommand = new DelegateCommand<bool?>(async isFourWire => await RunSafeAsync(async () =>
            {
                if (isFourWire.HasValue)
                {
                    await Smu.SetFourWireModeAsync(isFourWire.Value);
                    StatusMessage = isFourWire.Value ? "已切换为四线制 (4-Wire)" : "已切换为二线制 (2-Wire)";
                }
            }));
        }

        private async Task RunSafeAsync(Func<Task> action)
        {
            try { await action(); }
            catch (Exception ex) { StatusMessage = $"异常: {ex.Message}"; }
        }
    }
}
