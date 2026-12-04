using DM.InstrumentLib.Core;
using DM.InstrumentLib.Instruments.UvLamp;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.Dc65
{
    public sealed class Dc65ViewModel : BindableBase
    {
        private readonly IDc65LampService _service;
   
        public Dc65ViewModel(IDc65LampService service)
        {
            _service = service;

            Channels = new ObservableCollection<LampChannelItem>();
            for (int i = 1; i <= 4; i++) Channels.Add(new LampChannelItem { Index = i });

            ApplyAvailability();

            _service.PropertyChanged += (s, e) =>
            {
                ApplyAvailability();

                RaisePropertyChanged(nameof(IsConnected));
                RaisePropertyChanged(nameof(IsBusy));
                RaisePropertyChanged(nameof(PortName));
                RaisePropertyChanged(nameof(AvailableChannelCount));
                RaisePropertyChanged(nameof(LastAppliedBrightness));

                ApplyBrightnessCommand.RaiseCanExecuteChanged();
                OpenChannelsCommand.RaiseCanExecuteChanged();
                CloseChannelsCommand.RaiseCanExecuteChanged();
                TurnOffAllCommand.RaiseCanExecuteChanged();
            };

            SelectAllCommand = new DelegateCommand(OnSelectAll);
            ClearAllCommand = new DelegateCommand(OnClearAll);

            ApplyBrightnessCommand = new DelegateCommand(
             async () => await RunSafeAsync(() => _service.ApplyBrightnessAsync(Brightness)), CanApply);

            OpenChannelsCommand = new DelegateCommand(
                async () => await RunSafeAsync(() => _service.ApplyChannelsAsync(Selected(), true)), CanApply);

            CloseChannelsCommand = new DelegateCommand(
                async () => await RunSafeAsync(() => _service.ApplyChannelsAsync(Selected(), false)), CanApply);

            TurnOffAllCommand = new DelegateCommand(
                async () => await RunSafeAsync(_service.TurnOffAllAsync), CanApply);
        }

        // ───── 数据 ─────
        public ObservableCollection<LampChannelItem> Channels { get; }

        public bool IsConnected => _service.IsConnected;
        public bool IsBusy => _service.IsBusy;
        public string PortName => _service.PortName;
        public int AvailableChannelCount => _service.AvailableChannelCount;
        public int LastAppliedBrightness => _service.LastAppliedBrightness;

        private string _statusMessage = "";
        public string StatusMessage
        {
            get => _statusMessage;
            private set => SetProperty(ref _statusMessage, value);
        }


        private int _brightness = 128;
        public int Brightness
        {
            get => _brightness;
            set => SetProperty(ref _brightness, value);
        }

        // ───── 命令 ─────
        public DelegateCommand SelectAllCommand { get; }
        public DelegateCommand ClearAllCommand { get; }
        public DelegateCommand ApplyBrightnessCommand { get; }
        public DelegateCommand OpenChannelsCommand { get; }
        public DelegateCommand CloseChannelsCommand { get; }
        public DelegateCommand TurnOffAllCommand { get; }

        // ───── 内部 ─────
        private void ApplyAvailability()
        {
            foreach (LampChannelItem channel in Channels)
            {
                channel.IsAvailable = channel.Index <= _service.AvailableChannelCount;
                if (!channel.IsAvailable) channel.IsSelected = false;
            }
        }

        private void OnSelectAll()
        {
            foreach (LampChannelItem c in Channels.Where(x => x.IsAvailable))
                c.IsSelected = true;
        }

        private void OnClearAll()
        {
            foreach (LampChannelItem c in Channels)
                c.IsSelected = false;
        }

        private int[] Selected()
        {
            return Channels.Where(c => c.IsAvailable && c.IsSelected)
                           .Select(c => c.Index)
                           .ToArray();
        }

        private bool CanApply()
        {
            return IsConnected && !IsBusy;
        }

        private async Task RunSafeAsync(Func<Task> action)
        {
            try
            {
                StatusMessage = "";
                await action();
            }
            catch (Exception ex)
            {
                StatusMessage = "失败：" + ex.Message;
            }
        }
    }
}
