using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Calibration
{
    public static class AffineSolver
    {
        /// <summary>最小二乘仿射求解，至少 3 个有效且不共线的点。无效点（NaN、无穷大）自动忽略。</summary>
        public static bool TrySolve(IReadOnlyList<CalibPair> points, out AffineMatrix matrix, out CalibrationReport report, out string error)
        {
            matrix = null; report = null; error = null;
            if (points == null) { error = "点集为空。"; return false; }
            var p = points.Where(x => x.IsFinite).ToList();
            if (p.Count < 3) { error = "至少需要 3 组有效点（当前 " + p.Count + " 组）。"; return false; }

            // 坐标归一化：平移到重心、缩放到平均距离 1，避免大数相减丢精度
            double mx = p.Average(q => q.CamX), my = p.Average(q => q.CamY);
            double s = p.Average(q => Math.Sqrt((q.CamX - mx) * (q.CamX - mx) + (q.CamY - my) * (q.CamY - my)));
            if (s < 1e-9) { error = "相机坐标全部重合，无法求解。"; return false; }

            double suu = 0, suv = 0, svv = 0, su = 0, sv = 0; int n = p.Count;
            foreach (var q in p)
            {
                double u = (q.CamX - mx) / s, v = (q.CamY - my) / s;
                suu += u * u; suv += u * v; svv += v * v; su += u; sv += v;
            }
            double det = suu * (svv * n - sv * sv) - suv * (suv * n - sv * su) + su * (suv * sv - svv * su);
            if (Math.Abs(det) < 1e-9 * n) { error = "相机坐标共线或过于集中，无法求解（点要分布在一个平面区域内）。"; return false; }

            double a, b, c, d, e, f;
            Fit(p, mx, my, s, suu, suv, svv, su, sv, n, det, false, out a, out b, out c);
            Fit(p, mx, my, s, suu, suv, svv, su, sv, n, det, true, out d, out e, out f);
            var m = new AffineMatrix(a, b, c, d, e, f);

            double sum = 0, max = 0; int maxIdx = p[0].Index;
            foreach (var q in p)
            {
                double rx, ry; m.Apply(q.CamX, q.CamY, out rx, out ry);
                double err = Math.Sqrt((rx - q.RobotX) * (rx - q.RobotX) + (ry - q.RobotY) * (ry - q.RobotY));
                sum += err * err; if (err > max) { max = err; maxIdx = q.Index; }
            }
            matrix = m;
            report = new CalibrationReport { Count = n, Rms = Math.Sqrt(sum / n), Max = max, MaxIndex = maxIdx };
            return true;
        }

        /// <summary>解一行：out = pa·u + pb·v + pc（归一化坐标），再还原到原始相机坐标。Cramer 法则。</summary>
        private static void Fit(List<CalibPair> p, double mx, double my, double s, double suu, double suv, double svv, double su, double sv,
                                int n, double det, bool useY, out double A, out double B, out double C)
        {
            double r0 = 0, r1 = 0, r2 = 0;
            foreach (var q in p)
            {
                double u = (q.CamX - mx) / s, v = (q.CamY - my) / s, t = useY ? q.RobotY : q.RobotX;
                r0 += u * t; r1 += v * t; r2 += t;
            }
            double pa = Det3(r0, suv, su, r1, svv, sv, r2, sv, n) / det;
            double pb = Det3(suu, r0, su, suv, r1, sv, su, r2, n) / det;
            double pc = Det3(suu, suv, r0, suv, svv, r1, su, sv, r2) / det;
            A = pa / s; B = pb / s; C = pc - A * mx - B * my;
        }

        private static double Det3(double a, double b, double c, double d, double e, double f, double g, double h, double i)
        { return a * (e * i - f * h) - b * (d * i - f * g) + c * (d * h - e * g); }
    }
}
