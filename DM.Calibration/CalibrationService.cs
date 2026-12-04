using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Calibration
{
    public interface INinePointCalibrationService
    {
        bool TrySolve(IReadOnlyList<CalibPair> points, out AffineMatrix matrix, out CalibrationReport report, out string error);
        void Transform(AffineMatrix matrix, double camX, double camY, out double robotX, out double robotY);
        /// <summary>按文件路径换算。文件按修改时间缓存，托盘取点这类高频调用不会反复读盘；文件被替换后自动重读。</summary>
        void Transform(string matrixPath, double camX, double camY, out double robotX, out double robotY);
        void Save(string filePath, AffineMatrix matrix);
        AffineMatrix Load(string filePath);
    }

    public sealed class NinePointCalibrationService : INinePointCalibrationService
    {
        private sealed class Entry { public DateTime Stamp; public long Length; public AffineMatrix M; }
        private readonly ConcurrentDictionary<string, Entry> _cache = new ConcurrentDictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);

        public bool TrySolve(IReadOnlyList<CalibPair> points, out AffineMatrix matrix, out CalibrationReport report, out string error)
        { return AffineSolver.TrySolve(points, out matrix, out report, out error); }

        public void Transform(AffineMatrix m, double camX, double camY, out double rx, out double ry)
        {
            if (m == null) throw new ArgumentNullException("m", "矩阵为空，请先标定或加载标定文件。");
            m.Apply(camX, camY, out rx, out ry);
        }

        public void Transform(string path, double camX, double camY, out double rx, out double ry)
        { Transform(Cached(path), camX, camY, out rx, out ry); }

        public void Save(string filePath, AffineMatrix m) { CalibFile.Save(filePath, m); _cache.TryRemove(Path.GetFullPath(filePath), out _); }
        public AffineMatrix Load(string filePath) { return CalibFile.Load(filePath); }

        private AffineMatrix Cached(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("标定文件路径为空。");
            string full = Path.GetFullPath(path);
            var fi = new FileInfo(full);
            if (!fi.Exists) throw new FileNotFoundException("标定文件不存在：" + full, full);
            Entry e;
            if (_cache.TryGetValue(full, out e) && e.Stamp == fi.LastWriteTimeUtc && e.Length == fi.Length) return e.M;
            var m = CalibFile.Load(full);
            _cache[full] = new Entry { Stamp = fi.LastWriteTimeUtc, Length = fi.Length, M = m };
            return m;
        }
    }
}
