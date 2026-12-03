using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.TrayMap.Models
{
    public sealed class GridPoint : BindableBase
    {
        private bool _isOccupied;
        private bool _isSelect;

        public string TrayId { get; set; }
        public int Row { get; set; }
        public int Column { get; set; }
        public double X { get; set; }
        public double Y { get; set; }
        public double RecWidth { get; set; }
        public double RecHeight { get; set; }
        public int Index { get; set; }

        public bool IsOccupied
        {
            get => _isOccupied;
            set => SetProperty(ref _isOccupied, value);
        }

        public bool IsSelect
        {
            get => _isSelect;
            set => SetProperty(ref _isSelect, value);
        }
    }
}
