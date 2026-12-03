using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;

namespace DM.TrayMap.Models
{
    public sealed class TrayViewModelItem : BindableBase
    {
        /// <summary>格子之间的固定间隙（像素）。改这里一处即可，XAML 自动跟着变。</summary>
        public const double CellGap = 4;

        private TrayConfig _config;
        private ObservableCollection<GridPoint> _points = new ObservableCollection<GridPoint>();

        public string TrayId { get; set; }

        public TrayConfig Config
        {
            get => _config;
            //set => SetProperty(ref _config, value);
            set
            {
                if (SetProperty(ref _config, value))
                {
                    RaisePropertyChanged(nameof(GridRows));
                    RaisePropertyChanged(nameof(GridColumns));
                    RaisePropertyChanged(nameof(ButtonWidth));
                    RaisePropertyChanged(nameof(ButtonHeight));
                    RaisePropertyChanged(nameof(PanelWidth));
                    RaisePropertyChanged(nameof(PanelHeight));
                    RaisePropertyChanged(nameof(CellMargin));
                }
            }
        }

        public ObservableCollection<GridPoint> Points
        {
            get => _points;
            set => SetProperty(ref _points, value);
        }


        public int GridRows => Config?.Rows ?? 0;
        public int GridColumns => Config?.Columns ?? 0;

        public double ButtonWidth => Config?.CellWidth ?? 24;
        public double ButtonHeight => Config?.CellHeight ?? 24;

        /// <summary>每个矩形四周的边距 = 间隙的一半。</summary>
        public Thickness CellMargin => new Thickness(CellGap / 2.0);

        /// <summary>面板宽 = 列数 × (格子宽 + 间隙)。</summary>
        public double PanelWidth => GridColumns * (ButtonWidth + CellGap);

        /// <summary>面板高 = 行数 × (格子高 + 间隙)。</summary>
        public double PanelHeight => GridRows * (ButtonHeight + CellGap);

    }
}
