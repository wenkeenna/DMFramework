using DM.Motion.Models;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack.Motion
{
    /// <summary>轴名常量：任务、脚本、代码里引用轴时用，避免写错字符串。</summary>
    public static class Axes
    {
        public const string Gx = "Gx";
        public const string Gy = "Gy";
        public const string GlueZ = "Glue";
        public const string CamZ = "Cam";

        public const string LeftX = "L_X";
        public const string LeftY = "L_Y";
        public const string LeftZ = "L_Z";

        public const string LeftRx = "L_Rx";
        public const string LeftRy = "L_Ry";
        public const string LeftRz = "L_Rz";
      
        public const string RightX = "R_X";
        public const string RightY = "R_Y";
        public const string RightZ = "R_Z";

        public const string RightRx = "R_Rx";
        public const string RightRy = "R_Ry";
        public const string RightRz = "R_Rz";
    }

    /// <summary>IO 名常量。</summary>
    public static class Io
    {
        // 输入
        public const string EStop = "急停按钮";
        public const string GlueDown = "点胶下限";
        public const string GlueUp = "点胶上限";
        public const string Vacuum = "真空到位";
        // 输出
        public const string GlueCylinder = "点胶气缸";
        public const string GlueValve = "点胶机";
        public const string VacuumOn = "真空阀";
    }

    /// <summary>X 客户点胶机的运动配置。改这个类需要重新编译发布。</summary>
    public sealed class XMotionProfile : MotionProfileBase
    {
        public override string Name => "X 客户点胶机 V2";

        protected override void Define()
        {
            Driver("Leadshine");

            // ───── 轴：名称, 卡号, 轴号, 脉冲/单位, 最高速度 ─────
            Axis(Axes.Gx, card: 0, index: 0, pulsePerUnit: 1000, maxVelocity: 300)
            .SoftLimit(0, 300)
            .DefaultVelocity(100)
            .AccDec(0.1, 0.1)
            .Home(velocity: 20, offset: 1.0);

            Axis(Axes.Gy, card: 0, index: 1, pulsePerUnit: 1000, maxVelocity: 300)
            .SoftLimit(0, 300)
            .DefaultVelocity(100)
            .AccDec(0.1, 0.1)
            .Home(velocity: 20, offset: 1.0);

            Axis(Axes.GlueZ, card: 0, index: 2, pulsePerUnit: 2000, maxVelocity: 100)
            .SoftLimit(0, 80)
            .DefaultVelocity(30)
            .AccDec(0.15, 0.15)
            .InPosTolerance(0.005)
            .Home(velocity: 10, offset: 0.5);


            Axis(Axes.CamZ, card: 0, index: 3, pulsePerUnit: 2000, maxVelocity: 100)
            .SoftLimit(0, 80)
            .DefaultVelocity(30)
            .AccDec(0.15, 0.15)
            .InPosTolerance(0.005)
            .Home(velocity: 10, offset: 0.5);


            Axis(Axes.LeftX, card: 1, index: 0, pulsePerUnit: 2000, maxVelocity: 80)
            .SoftLimit(0, 60)
            .DefaultVelocity(20)
            .AccDec(0.2, 0.2);

            Axis(Axes.LeftY, card: 1, index: 0, pulsePerUnit: 2000, maxVelocity: 80)
            .SoftLimit(0, 60)
            .DefaultVelocity(20)
            .AccDec(0.2, 0.2);

            Axis(Axes.LeftZ, card: 1, index: 0, pulsePerUnit: 2000, maxVelocity: 80)
            .SoftLimit(0, 60)
            .DefaultVelocity(20)
            .AccDec(0.2, 0.2);

            Axis(Axes.LeftRx, card: 1, index: 0, pulsePerUnit: 2000, maxVelocity: 80)
            .SoftLimit(0, 60)
            .DefaultVelocity(20)
            .AccDec(0.2, 0.2);

            Axis(Axes.LeftRy, card: 1, index: 0, pulsePerUnit: 2000, maxVelocity: 80)
            .SoftLimit(0, 60)
            .DefaultVelocity(20)
            .AccDec(0.2, 0.2);

            Axis(Axes.LeftRz, card: 1, index: 0, pulsePerUnit: 2000, maxVelocity: 80)
            .SoftLimit(0, 60)
            .DefaultVelocity(20)
            .AccDec(0.2, 0.2);





            Axis(Axes.RightX, card: 1, index: 1, pulsePerUnit: 2000, maxVelocity: 80)
             .SoftLimit(0, 60)
             .DefaultVelocity(20)
             .AccDec(0.2, 0.2);

            Axis(Axes.RightY, card: 1, index: 1, pulsePerUnit: 2000, maxVelocity: 80)
             .SoftLimit(0, 60)
             .DefaultVelocity(20)
             .AccDec(0.2, 0.2);

            Axis(Axes.RightZ, card: 1, index: 1, pulsePerUnit: 2000, maxVelocity: 80)
            .SoftLimit(0, 60)
            .DefaultVelocity(20)
            .AccDec(0.2, 0.2);

            Axis(Axes.RightRx, card: 1, index: 1, pulsePerUnit: 2000, maxVelocity: 80)
             .SoftLimit(0, 60)
             .DefaultVelocity(20)
             .AccDec(0.2, 0.2);

            Axis(Axes.RightRy, card: 1, index: 1, pulsePerUnit: 2000, maxVelocity: 80)
            .SoftLimit(0, 60)
            .DefaultVelocity(20)
            .AccDec(0.2, 0.2);

            Axis(Axes.RightRz, card: 1, index: 1, pulsePerUnit: 2000, maxVelocity: 80)
            .SoftLimit(0, 60)
            .DefaultVelocity(20)
            .AccDec(0.2, 0.2);




            // ───── 输入 ─────
            Input(Io.EStop, card: 0, bit: 0, inverted: true).Group("安全").Hide();  // 急停：不在 IO 页面显示，监控器仍会读
            Input(Io.GlueDown, card: 0, bit: 3).Group("点胶");
            Input(Io.GlueUp, card: 0, bit: 4).Group("点胶");
            Input(Io.Vacuum, card: 0, bit: 5).Group("真空");

            // ───── 输出 ─────
            Output(Io.GlueCylinder, card: 0, bit: 2).Group("点胶").Icon("\uE8A0");
            Output(Io.GlueValve, card: 0, bit: 5).Group("点胶").NoManual();   // 禁止在手动页面误点，脚本和任务仍可操作
            Output(Io.VacuumOn, card: 0, bit: 6).Group("真空");
        }
    }
}
