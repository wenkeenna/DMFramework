using DM.TrayMap.Events;
using DM.TrayMap.Models;
using DM.TrayMap.Services;
using Prism.Commands;
using Prism.Events;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows;

namespace DM.TrayMap.ViewModels
{
    public class TrayViewModel : BindableBase
    {
        private readonly ITrayGridService _service;

        public ObservableCollection<TrayViewModelItem> Trays { get; } = new ObservableCollection<TrayViewModelItem>();
        public ICommand PointClickCommand { get; }
        public ICommand ResetIndexCommand { get; }

        public DelegateCommand<object> GetCommand { get; }

        public TrayViewModel(ITrayGridService service, IEventAggregator eventAggregator)
        {
            _service = service;

            PointClickCommand = new DelegateCommand<GridPoint>(OnPointClick);
            ResetIndexCommand = new DelegateCommand<string>(OnResetIndex);
            GetCommand = new DelegateCommand<object>(OnGetCommand);

            eventAggregator.GetEvent<TrayConfigChangedEvent>().Subscribe(OnTrayConfigChanged);
            eventAggregator.GetEvent<TrayRemovedEvent>().Subscribe(OnTrayRemoved);

            Reload();
        }

        private void OnGetCommand(object obj)
        {
            try
            {
                _service.GetNextPointCoordinates(obj.ToString());
            }
            catch (Exception ex)
            {

                MessageBox.Show(ex.Message);
            }

        }


        private void OnPointClick(GridPoint point)
        {
            if (point == null) return;
            _service.SetPointSelect(point.TrayId, point.Row, point.Column);
            _service.SetCurrentIndex(point.TrayId, point.Index);
        }

        private void OnResetIndex(string trayId)
        {
            if (string.IsNullOrWhiteSpace(trayId)) return;
            _service.ResetIndex(trayId);
        }

        private void OnTrayConfigChanged(TrayConfig config)
        {
            var vm = Trays.FirstOrDefault(t => t.TrayId == config.Id);
            var points = _service.GetTrayPoints(config.Id);

            if (vm == null)
            {
                Trays.Add(new TrayViewModelItem
                {
                    TrayId = config.Id,
                    Config = config,
                    Points = new ObservableCollection<GridPoint>(points)
                });
                return;
            }

            vm.Config = config;
            vm.Points = new ObservableCollection<GridPoint>(points);
        }

        private void OnTrayRemoved(string trayId)
        {
            var vm = Trays.FirstOrDefault(t => t.TrayId == trayId);
            if (vm != null) Trays.Remove(vm);
        }

        private void Reload()
        {
            Trays.Clear();
            foreach (var kv in _service.GetAllTrays())
            {
                Trays.Add(new TrayViewModelItem
                {
                    TrayId = kv.Key,
                    Config = kv.Value.Config,
                    Points = new ObservableCollection<GridPoint>(kv.Value.Points)
                });
            }
        }
    }
}
