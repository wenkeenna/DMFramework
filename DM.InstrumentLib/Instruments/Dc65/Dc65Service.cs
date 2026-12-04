using DM.InstrumentLib.Core;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.Dc65
{
    /// <summary>DC65 视觉光源：4 通道开关 + 亮度设置。</summary>
    public sealed class Dc65Service : InstrumentServiceBase, IDc65LampService
    {
        private readonly Dc65Driver _driver = new Dc65Driver();

        public Dc65Service(string id, string resource, int channelCount = 4,
                           IInstrumentInterlock interlock = null)
            : base(id, resource, interlock)
        {
            AvailableChannelCount = channelCount;
            PollMsOnConnect = 0;                 // 光源不需要轮询
        }

        public override string InstrumentName => "DC65 视觉光源";

        // ───── 基类钩子 ─────
        protected override bool ConnectDriver(string resourceName) { return _driver.Connect(resourceName); }
        protected override void DisconnectDriver() { _driver.Disconnect(); }
        protected override void PollTick() { }

        // ───── 状态 ─────
        public string PortName => ResourceName;

        private bool _isBusy;
        public bool IsBusy { get => _isBusy; private set => SetProperty(ref _isBusy, value); }

        private int _availableChannelCount = 4;
        public int AvailableChannelCount
        {
            get => _availableChannelCount;
            private set => SetProperty(ref _availableChannelCount, value);
        }

        private int _lastAppliedBrightness;
        public int LastAppliedBrightness
        {
            get => _lastAppliedBrightness;
            private set => SetProperty(ref _lastAppliedBrightness, value);
        }

        // ───── 生命周期 ─────
        public override async Task CloseAsync()
        {
            try
            {
                if (IsConnected) await TurnOffAllAsync();     // 关软件先灭灯
            }
            catch (Exception) { }

            await base.CloseAsync();
        }

        // ───── 亮度（循环 + 延时在服务层）─────
        public async Task ApplyBrightnessAsync(int brightness)
        {
            if (!IsConnected) throw new InvalidOperationException("DC65 未连接");

            if (brightness < 0) brightness = 0;
            if (brightness > 0xFFF) brightness = 0xFFF;

            IsBusy = true;
            try
            {
                for (int i = 1; i <= AvailableChannelCount; i++)
                {
                    int channel = i;
                    int value = brightness;

                    await Task.Run(() => _driver.SetBrightness(channel, value));
                    await Task.Delay(50);
                }

                LastAppliedBrightness = brightness;
            }
            finally { IsBusy = false; }
        }

        public async Task ApplyChannelsAsync(IReadOnlyCollection<int> channels, bool turnOn)
        {
            if (!IsConnected) throw new InvalidOperationException("DC65 未连接");
            if (channels == null || channels.Count == 0) return;

            IsBusy = true;
            try
            {
                foreach (int item in channels)
                {
                    int channel = item;

                    if (turnOn) await Task.Run(() => _driver.LightOn(channel));
                    else await Task.Run(() => _driver.LightOff(channel));

                    await Task.Delay(30);
                }
            }
            finally { IsBusy = false; }
        }

        public Task TurnOffAllAsync()
        {
            var all = new int[AvailableChannelCount];
            for (int i = 0; i < all.Length; i++) all[i] = i + 1;

            return ApplyChannelsAsync(all, false);
        }

        public override void Dispose()
        {
            base.Dispose();
            try { _driver.Dispose(); } catch (Exception) { }
        }
    }
}
