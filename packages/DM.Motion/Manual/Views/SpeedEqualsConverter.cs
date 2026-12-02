using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Data;

namespace DM.Motion.Manual.Views
{
    public sealed class SpeedEqualsConverter : IValueConverter
    {
        private static double P(object p) { return double.Parse((string)p, CultureInfo.InvariantCulture); }
        public object Convert(object v, Type t, object p, CultureInfo c) { return v is double && Math.Abs((double)v - P(p)) < 1e-9; }
        public object ConvertBack(object v, Type t, object p, CultureInfo c) { return (v is bool && (bool)v) ? (object)P(p) : Binding.DoNothing; }
    }
}
