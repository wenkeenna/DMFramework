using DM.Core.Logging;
using DM.InstrumentLib.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.UvLamp
{
    //public sealed class UvLampService : InstrumentServiceBase, IUvLampService
    //{
    //    private readonly UvLampDriver _driver;

    //    public UvLampService(string id, string resource, IAppLogger log, int channelCount = 4,
    //                         IInstrumentInterlock interlock = null)
    //        : base(id, resource, interlock)
    //    {
    //        _driver = new UvLampDriver(log);
    //        AvailableChannelCount = channelCount;
    //        PollMsOnConnect = 0;                 // 不需要轮询
    //    }

    //    public override string InstrumentName => "UV 灯控制器";

    //    protected override bool ConnectDriver(string r) { return _driver.Connect(r); }
    //    protected override void DisconnectDriver() { _driver.Disconnect(); }
    //    protected override void PollTick() { }

    //    public string PortName => ResourceName;

    //    private bool _isBusy;
    //    public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }

    //    private int _channels = 4;
    //    public int AvailableChannelCount { get => _channels; private set => SetProperty(ref _channels, value); }

    //    private int _lastIntensity;
    //    public int LastAppliedIntensity { get => _lastIntensity; private set => SetProperty(ref _lastIntensity, value); }

    //    public override async Task CloseAsync()
    //    {
    //        try { if (IsConnected) await TurnOffAllAsync(); } catch (Exception) { }
    //        await base.CloseAsync();
    //    }

    //    public async Task ApplyIntensityAsync(int value)
    //    {
    //        if (!IsConnected) throw new InvalidOperationException("UV 灯未连接");

    //        IsBusy = true;
    //        try
    //        {
    //            for (int i = 1; i <= AvailableChannelCount; i++)
    //            {
    //                await Task.Run(() => _driver.SetIntensity(i, value));
    //                await Task.Delay(100);
    //            }
    //            LastAppliedIntensity = value;
    //        }
    //        finally { IsBusy = false; }
    //    }

    //    public async Task ApplyChannelsAsync(byte channelMask)
    //    {
    //        if (!IsConnected) throw new InvalidOperationException("UV 灯未连接");

    //        IsBusy = true;
    //        try { await Task.Run(() => _driver.SetChannels(channelMask)); }
    //        finally { IsBusy = false; }
    //    }

    //    public Task TurnOffAllAsync() { return ApplyChannelsAsync(0x00); }

    //    public override void Dispose()
    //    {
    //        base.Dispose();
    //        try { _driver.Dispose(); } catch (Exception) { }
    //    }
    //}


    public sealed class UvLampService : InstrumentServiceBase, IUvLampService
    {
        private readonly UvLampDriver _driver = new UvLampDriver();

        public UvLampService(string id, string resource, int channelCount = 4, IInstrumentInterlock interlock = null)
            : base(id, resource, interlock)
        {
            AvailableChannelCount = channelCount;
            PollMsOnConnect = 0;                 // ★ 灯不需要轮询
        }

        public override string InstrumentName => "UV 灯控制器";

        protected override bool ConnectDriver(string r) => _driver.Connect(r);
        protected override void DisconnectDriver() => _driver.Disconnect();
        protected override void PollTick() { }

        public string PortName => ResourceName;

        private bool _isBusy;
        public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }

        private int _channels = 4;
        public int AvailableChannelCount { get => _channels; private set => SetProperty(ref _channels, value); }

        private int _lastIntensity;
        public int LastAppliedIntensity { get => _lastIntensity; private set => SetProperty(ref _lastIntensity, value); }



        /// <summary>★ 通道遍历 + 延时留在服务层</summary>
        public async Task ApplyIntensityAsync(int value)
        {
            if (!IsConnected) throw new InvalidOperationException("UV 灯未连接");

            IsBusy = true;
            try
            {
                for (int i = 1; i <= AvailableChannelCount; i++)
                {
                    int channel = i;
                    await Task.Run(() => _driver.SetIntensity(channel, value));
                    await Task.Delay(100);
                }

                LastAppliedIntensity = value;
            }
            finally { IsBusy = false; }
        }

        public async Task ApplyChannelsAsync(byte mask)
        {
            if (!IsConnected) throw new InvalidOperationException("UV 灯未连接");

            IsBusy = true;
            try { await Task.Run(() => _driver.SetChannels(mask)); }
            finally { IsBusy = false; }
        }

        public Task TurnOffAllAsync() => ApplyChannelsAsync(0x00);
    }



}
