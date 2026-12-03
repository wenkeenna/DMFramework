using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.TrayMap.Models
{
    public sealed class TrayConfig
    {
        public string Id { get; set; }
        public int Rows { get; set; }
        public int Columns { get; set; }
        public double CellWidth { get; set; }
        public double CellHeight { get; set; }
        public double OriginX { get; set; }
        public double OriginY { get; set; }
    }
}
