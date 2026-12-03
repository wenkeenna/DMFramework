using DM.TrayMap.Events;
using DM.TrayMap.Models;
using Prism.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.TrayMap.Services
{
    public sealed class TrayGridService : ITrayGridService
    {
        private readonly Dictionary<string, (TrayConfig Config, List<GridPoint> Points)> _trays
            = new Dictionary<string, (TrayConfig, List<GridPoint>)>(StringComparer.OrdinalIgnoreCase);

        private readonly Dictionary<string, int> _currentIndices
            = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

        private readonly IEventAggregator _eventAggregator;

        public TrayGridService(IEventAggregator eventAggregator)
        {
            _eventAggregator = eventAggregator;
        }

        public void AddTray(TrayConfig config)
        {
            if (config == null || string.IsNullOrWhiteSpace(config.Id))
                throw new ArgumentNullException(nameof(config));

            if (_trays.ContainsKey(config.Id))
                throw new InvalidOperationException("Tray already exists: " + config.Id);

            var points = GeneratePoints(config);
            _trays[config.Id] = (config, points);
            _currentIndices[config.Id] = 0;
            _eventAggregator.GetEvent<TrayConfigChangedEvent>().Publish(config);
        }

        public void RemoveTray(string trayId)
        {
            if (!_trays.Remove(trayId))
                throw new InvalidOperationException("Tray not found: " + trayId);

            _currentIndices.Remove(trayId);
            _eventAggregator.GetEvent<TrayRemovedEvent>().Publish(trayId);
        }

        public List<GridPoint> GetTrayPoints(string trayId)
        {
            if (!_trays.TryGetValue(trayId, out var tray))
                throw new InvalidOperationException("Tray not found: " + trayId);
            return tray.Points;
        }

        public TrayConfig GetTrayConfig(string trayId)
        {
            if (!_trays.TryGetValue(trayId, out var tray))
                throw new InvalidOperationException("Tray not found: " + trayId);
            return tray.Config;
        }

        public GridPoint GetPoint(string trayId, int row, int column)
        {
            return GetTrayPoints(trayId).FirstOrDefault(p => p.Row == row && p.Column == column);
        }

        public Dictionary<string, (TrayConfig Config, List<GridPoint> Points)> GetAllTrays()
        {
            return _trays;
        }

        public void UpdateTrayConfig(string trayId, TrayConfig config)
        {
            if (config == null || !string.Equals(config.Id, trayId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException("Tray ID cannot be changed.");

            if (!_trays.ContainsKey(trayId))
                throw new InvalidOperationException("Tray not found: " + trayId);

            var points = GeneratePoints(config);
            _trays[trayId] = (config, points);
            _currentIndices[trayId] = 0;
            _eventAggregator.GetEvent<TrayConfigChangedEvent>().Publish(config);
        }

        public void SetPointOccupied(string trayId, int row, int column, bool isOccupied)
        {
            var point = GetPoint(trayId, row, column);
            if (point == null) return;
            point.IsSelect = false;
            point.IsOccupied = isOccupied;
        }

        public (double X, double Y) GetNextPointCoordinates(string trayId)
        {
            var points = GetTrayPoints(trayId);
            if (!_currentIndices.ContainsKey(trayId))
                _currentIndices[trayId] = 0;

            var index = _currentIndices[trayId];
            if (index < 0 || index >= points.Count)
                throw new InvalidOperationException("Current index out of range.");

            var p = points[index];
            p.IsOccupied = true;
            p.IsSelect = false;
            _currentIndices[trayId] = index + 1;
            return (p.X, p.Y);
        }

        public void ResetIndex(string trayId)
        {
            if (!_trays.ContainsKey(trayId))
                return;

            _currentIndices[trayId] = 0;
            foreach (var p in GetTrayPoints(trayId))
            {
                p.IsOccupied = false;
                p.IsSelect = false;
            }
        }

        public void SetCurrentIndex(string trayId, int index)
        {
            var points = GetTrayPoints(trayId);
            if (index < 0 || index >= points.Count)
                throw new ArgumentOutOfRangeException(nameof(index));
            _currentIndices[trayId] = index;
        }

        public void SetPointSelect(string trayId, int row, int column)
        {
            var points = GetTrayPoints(trayId);
            foreach (var p in points) p.IsSelect = false;
            var target = points.FirstOrDefault(p => p.Row == row && p.Column == column);
            if (target != null) target.IsSelect = true;
        }

        private static List<GridPoint> GeneratePoints(TrayConfig config)
        {
            var points = new List<GridPoint>();
            var index = 0;

            for (var row = 0; row < config.Rows; row++)
            {
                for (var col = 0; col < config.Columns; col++)
                {
                    points.Add(new GridPoint
                    {
                        TrayId = config.Id,
                        Row = row,
                        Column = col,
                        X = config.OriginX + col * config.CellWidth,
                        Y = config.OriginY + row * config.CellHeight,
                        RecWidth = config.CellWidth,
                        RecHeight = config.CellHeight,
                        Index = index++,
                        IsOccupied = false,
                        IsSelect = false
                    });
                }
            }

            return points;
        }




    }
}
