using DM.Core.Devices;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Core
{

    /// <summary>
    /// 通用仪器服务。继承 IDeviceSession → 可以被 DeviceHub 统一连接/断开。
    /// </summary>
    public interface IInstrumentService : INotifyPropertyChanged, IDisposable, IDeviceSession
    {
        /// <summary>实例 id（SMU_A / SMU_B）。设备中心的键就是它，必须唯一。</summary>
        string Id { get; }

        /// <summary>型号名，给人看（"Keithley 2400 源表"）。</summary>
        string InstrumentName { get; }

        bool IsConnected { get; }
        bool IsPolling { get; }
        bool EnableInterlock { get; set; }

        Task<bool> OpenAsync(string resourceName);
        Task CloseAsync();
        void StartPolling(int intervalMs = 200);
        Task StopPollingAsync();
    }
}
