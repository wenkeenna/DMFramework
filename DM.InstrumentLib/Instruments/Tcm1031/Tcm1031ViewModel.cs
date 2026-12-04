using DM.InstrumentLib.Core;
using Prism.Commands;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.Tcm1031
{
    public sealed class Tcm1031ViewModel : BindableBase
    {
        private readonly ITcm1031Service _service;
        private readonly double _setTemp;

        public Tcm1031ViewModel(ITcm1031Service service)
        {
            _service = service;
            _setTemp = service.TargetTemp;

            _service.PropertyChanged += (s, e) =>
            {
                RaisePropertyChanged(nameof(IsConnected));
                RaisePropertyChanged(nameof(IsRunning));
                RaisePropertyChanged(nameof(CurrentTemp));
                RaisePropertyChanged(nameof(TargetTemp));
                RaisePropertyChanged(nameof(WorkStatusText));
                RaisePropertyChanged(nameof(IsCanStart));
                RaisePropertyChanged(nameof(IsCanStop));
                RaisePropertyChanged(nameof(CurrentTempColor));
            };



            StartCmd = new DelegateCommand(async () => await RunSafeAsync(_service.StartTempControlAsync));
            StopCmd = new DelegateCommand(async () => await RunSafeAsync(_service.StopTempControlAsync));
            SetTempCmd = new DelegateCommand(async () => await RunSafeAsync(() => _service.SetTargetTempAsync(SetTemp)));
        }

        public bool IsConnected => _service.IsConnected;
        public bool IsRunning => _service.IsRunning;
        public double CurrentTemp => _service.CurrentTemp;
        public double TargetTemp => _service.TargetTemp;

        private double _setTempValue;
        public double SetTemp { get => _setTempValue; set => SetProperty(ref _setTempValue, value); }

        public string WorkStatusText => _service.IsRunning ? "运行中" : "停止";
        public bool IsCanStart => _service.IsConnected && !_service.IsRunning;
        public bool IsCanStop => _service.IsConnected && _service.IsRunning;

        /// <summary>相差 1℃ 以内显示绿色，否则蓝色；未连接显示灰色。</summary>
        public string CurrentTempColor
        {
            get
            {
                if (!IsConnected) return "#7F8C8D";
                return Math.Abs(CurrentTemp - TargetTemp) <= 1 ? "#27AE60" : "#2980B9";
            }
        }


        public DelegateCommand StartCmd { get; }
        public DelegateCommand StopCmd { get; }
        public DelegateCommand SetTempCmd { get; }

        private async Task RunSafeAsync(Func<Task> action)
        {
            try { await action(); }
            catch (Exception ex) { System.Diagnostics.Debug.WriteLine(ex.Message); }
        }
    }
}
