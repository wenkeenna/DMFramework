using DM.InstrumentLib.Core;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.UvLamp
{
    //public sealed class UvLampChannelItem : BindableBase
    //{
    //    private bool _isOn;
    //    public int Index { get; set; }
    //    public string Name { get; set; }
    //    public bool IsOn { get => _isOn; set => SetProperty(ref _isOn, value); }
    //}

    public sealed class UvLampViewModel : BindableBase
    {
        private readonly IUvLampService _service;

        public UvLampViewModel(IUvLampService service)
        {
            _service = service;

            for (int i = 1; i <= 4; i++)
                Channels.Add(new LampChannelItem { Index = i, IsAvailable = i <= service.AvailableChannelCount });


            // 服务变化刷新
            _service.PropertyChanged += (s, e) =>
            {
                RaisePropertyChanged(nameof(IsConnected));
                RaisePropertyChanged(nameof(IsBusy));
                RaisePropertyChanged(nameof(PortName));
                RaisePropertyChanged(nameof(AvailableChannelCount));
                RaisePropertyChanged(nameof(LastAppliedIntensity));
            };


            SelectAllCommand = new DelegateCommand(() =>
            {
                foreach (LampChannelItem c in Channels)
                    if (c.IsAvailable) c.IsSelected = true;
            });

            ClearAllCommand = new DelegateCommand(() =>
            {
                foreach (LampChannelItem c in Channels)
                    c.IsSelected = false;
            });
            ApplyIntensityCommand = new DelegateCommand(async () => await RunSafeAsync(() => _service.ApplyIntensityAsync(SetValue)));
            ApplyChannelsCommand = new DelegateCommand(async () => await RunSafeAsync(() => _service.ApplyChannelsAsync(Mask())));
            TurnOffAllCommand = new DelegateCommand(async () => await RunSafeAsync(_service.TurnOffAllAsync));
        }

        public ObservableCollection<LampChannelItem> Channels { get; } = new ObservableCollection<LampChannelItem>();

        public bool IsConnected => _service.IsConnected;
        public bool IsBusy => _service.IsBusy;
        public string PortName => _service.PortName;
        public int AvailableChannelCount => _service.AvailableChannelCount;
        public int LastAppliedIntensity => _service.LastAppliedIntensity;

        private int _setValue = 100;
        public int SetValue { get => _setValue; set => SetProperty(ref _setValue, value); }

        public DelegateCommand SelectAllCommand { get; }
        public DelegateCommand ClearAllCommand { get; }
        public DelegateCommand ApplyIntensityCommand { get; }
        public DelegateCommand ApplyChannelsCommand { get; }
        public DelegateCommand TurnOffAllCommand { get; }

        private byte Mask()
        {
            byte m = 0;
            foreach (LampChannelItem c in Channels)
                if (c.IsAvailable && c.IsSelected) m |= (byte)(1 << (c.Index - 1));
            return m;
        }

        private async Task RunSafeAsync(Func<Task> action)
        {
            try { await action(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }
    }
}
