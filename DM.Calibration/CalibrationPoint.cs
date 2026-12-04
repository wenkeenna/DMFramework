using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Calibration
{
    /// <summary>DataGrid 里的一行：一组 Robot/Cam 对应点。</summary>
    public sealed class CalibrationPoint : BindableBase
    {
        private int _index;
        private double _robotX, _robotY, _camX, _camY;

        public int Index
        {
            get => _index;
            set => SetProperty(ref _index, value);
        }

        public double RobotX
        {
            get => _robotX;
            set => SetProperty(ref _robotX, value);
        }

        public double RobotY
        {
            get => _robotY;
            set => SetProperty(ref _robotY, value);
        }

        public double CamX
        {
            get => _camX;
            set => SetProperty(ref _camX, value);
        }

        public double CamY
        {
            get => _camY;
            set => SetProperty(ref _camY, value);
        }

        /// <summary>四个值都是有效数字才算完成。</summary>
        public bool IsComplete =>
            IsOk(RobotX) && IsOk(RobotY) && IsOk(CamX) && IsOk(CamY);

        public CalibPair ToPair() => new CalibPair(Index, CamX, CamY, RobotX, RobotY);

        private static bool IsOk(double v) => !double.IsNaN(v) && !double.IsInfinity(v);
    }
}
