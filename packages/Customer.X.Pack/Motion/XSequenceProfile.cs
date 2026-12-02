using DM.Motion.Sequence;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack.Motion
{
    public sealed class XSequenceProfile : ISequenceProfile
    {
        public IReadOnlyList<SequenceDef> Build()
        {
            return new SequenceBuilder()
                .Seq("Home")
                  .Stage("初始化").Out(Io.VacuumOn, false).Out(Io.GlueValve, false)
                  .Stage("点胶轴、相机轴").Home(Axes.GlueZ).Home("Cam")
                  .Stage("龙门Y").Home("GY")
                  .Stage("龙门X").Home("GX").Delay(100)
                  .Stage("龙门X到位").MoveTo("GX", "龙门复位.Gx", 18)
                  .Stage("左右Y").Home("L_Y").Home("R_Y")
                  .Stage("左右Z").Home("L_Z").Home("R_Z")
                  .Stage("左右X").Home("L_X").Home("R_X")
                  .Stage("Rx").Home("L_Rx").Home("R_Rx")
                  .Stage("Ry").Home("L_Ry").Home("R_Ry")
                  .Stage("Rz").Home("L_Rz").Home("R_Rz")
                  .Stage("确认").WaitIn(Io.GlueUp, true, 3000)
                .Seq("Reset")
                  .Stage("Glue/Cam").MoveTo("Glue", "龙门复位.Glue", 10).MoveTo("Cam", "龙门复位.Cam", 10)
                  .Stage("GY").MoveTo("GY", "龙门复位.Gy", 15)
                  .Stage("GX").MoveTo("GX", "龙门复位.Gx", 18)
                  .Stage("左右Y").MoveTo("L_Y", "左轴组复位.Y", 18).MoveTo("R_Y", "右轴组复位.Y", 18)
                  .Stage("左右Z").MoveTo("L_Z", "左轴组复位.Z", 18).MoveTo("R_Z", "右轴组复位.Z", 18)
                  .Stage("左右X").MoveTo("L_X", "左轴组复位.X", 18).MoveTo("R_X", "右轴组复位.X", 18)
                  .Stage("Rx").MoveTo("L_Rx", "左轴组复位.Rx", 18).MoveTo("R_Rx", "右轴组复位.Rx", 18)
                  .Stage("Ry").MoveTo("L_Ry", "左轴组复位.Ry", 18).MoveTo("R_Ry", "右轴组复位.Ry", 18)
                  .Stage("Rz").MoveTo("L_Rz", "左轴组复位.Rz", 18).MoveTo("R_Rz", "右轴组复位.Rz", 18)
                .Done();
        }
    }
}
