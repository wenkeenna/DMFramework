using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Calibration
{
    /// <summary>2×3 仿射矩阵。x' = A·x + B·y + C；y' = D·x + E·y + F（与 OpenCV 2×3 按行存储一致）。不可变。</summary>
    public sealed class AffineMatrix
    {
        public AffineMatrix(double a, double b, double c, double d, double e, double f)
        {
            foreach (double v in new[] { a, b, c, d, e, f })
                if (double.IsNaN(v) || double.IsInfinity(v)) throw new ArgumentException("矩阵含有无效数值。");
            A = a; B = b; C = c; D = d; E = e; F = f;
        }

        public double A { get; }
        public double B { get; }
        public double C { get; }
        public double D { get; }
        public double E { get; }
        public double F { get; }

        public void Apply(double x, double y, out double ox, out double oy)
        { ox = A * x + B * y + C; oy = D * x + E * y + F; }

        /// <summary>逆变换（机械坐标 → 相机坐标）。矩阵奇异时抛异常。</summary>
        public AffineMatrix Inverse()
        {
            double det = A * E - B * D;
            if (Math.Abs(det) < 1e-12) throw new InvalidOperationException("矩阵奇异，无法求逆。");
            double ia = E / det, ib = -B / det, id = -D / det, ie = A / det;
            return new AffineMatrix(ia, ib, -(ia * C + ib * F), id, ie, -(id * C + ie * F));
        }

        public double[] ToArray() { return new[] { A, B, C, D, E, F }; }

        public override string ToString()
        {
            Func<double, string> f = v => v.ToString("0.######", CultureInfo.InvariantCulture);
            return "[" + f(A) + " " + f(B) + " " + f(C) + "; " + f(D) + " " + f(E) + " " + f(F) + "]";
        }
    }

    /// <summary>一组对应点：相机坐标 → 机械坐标。</summary>
    public struct CalibPair
    {
        public CalibPair(int index, double camX, double camY, double robotX, double robotY)
        { Index = index; CamX = camX; CamY = camY; RobotX = robotX; RobotY = robotY; }
        public int Index; public double CamX, CamY, RobotX, RobotY;
        public bool IsFinite => Ok(CamX) && Ok(CamY) && Ok(RobotX) && Ok(RobotY);
        private static bool Ok(double v) { return !double.IsNaN(v) && !double.IsInfinity(v); }
    }

    public sealed class CalibrationReport
    {
        public int Count { get; set; }
        public double Rms { get; set; }          // 残差均方根（机械坐标单位）
        public double Max { get; set; }
        public int MaxIndex { get; set; }        // 残差最大的点的序号（CalibPair.Index）
        public override string ToString()
        { return "用 " + Count + " 点；残差 RMS " + Rms.ToString("0.####", CultureInfo.InvariantCulture) + "，最大 " + Max.ToString("0.####", CultureInfo.InvariantCulture) + "（点 " + MaxIndex + "）"; }
    }
}
