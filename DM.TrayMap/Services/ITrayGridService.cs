using DM.TrayMap.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.TrayMap.Services
{
    public interface ITrayGridService
    {
        void AddTray(TrayConfig config);
        void RemoveTray(string trayId);
        List<GridPoint> GetTrayPoints(string trayId);
        TrayConfig GetTrayConfig(string trayId);
        GridPoint GetPoint(string trayId, int row, int column);
        Dictionary<string, (TrayConfig Config, List<GridPoint> Points)> GetAllTrays();
        void UpdateTrayConfig(string trayId, TrayConfig config);
        void SetPointOccupied(string trayId, int row, int column, bool isOccupied);
        (double X, double Y) GetNextPointCoordinates(string trayId);
        void ResetIndex(string trayId);
        void SetCurrentIndex(string trayId, int index);
        void SetPointSelect(string trayId, int row, int column);
    }
}
