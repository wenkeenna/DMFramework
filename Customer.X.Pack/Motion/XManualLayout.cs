using DM.Motion.Manual;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack.Motion
{
    public sealed class XManualLayout : IManualLayout
    {
        public IReadOnlyList<ManualGroup> Build()
        {
            return new[]
            {
                new ManualGroup {
                    Name = "龙门组",
                    Pads =
                    {
                       // ManualPad.Cross("XY", "GX", "GY"),

                        new ManualPad("Gx/Gy")
                        {
                            Slots =
                            {
                                ManualPad.S(0, 1, "Gx",  false, "Gx+",  "\uE84d"),
                                ManualPad.S(2, 1, "Gx",  false, "Gx-",  "\uE84d"),

                                ManualPad.S(1, 0, "Gy",  false, "Gy+",  "\uE84d"),
                                ManualPad.S(1, 2, "Gy",  false, "Gy-",  "\uE84d"),
                            }
                        },

                        new ManualPad("Cam/Glue")
                        {
                            Slots =
                            {
                                ManualPad.S(0, 0, "Cam",  false, "Cam-",  "\uE84d"),
                                ManualPad.S(2, 0, "Cam",  true, "Cam+",  "\uE84c"),
                                ManualPad.S(0, 1, "Glue", false, "Glue-", "\uE84d"),
                                ManualPad.S(2, 1, "Glue", true, "Glue+", "\uE84c")
                            }
                        }
                    }
                },
                Fa("左FA", "L", false),
                Fa("右FA", "R", true)
            };
        }

        // 右侧 Z 键位方向与左侧相反（与原布局一致）
        private static ManualGroup Fa(string name, string p, bool right)
        {
            var g = new ManualGroup { Name = name };
            if (!right) g.SyncPairs = new Dictionary<string, string> { { "L_X", "R_X" }, { "L_Y", "R_Y" }, { "L_Z", "R_Z" } };

            g.Pads.Add(new ManualPad(right ? "Right" : "Left")
            {
                Slots = 
                {
                    ManualPad.S(0, 1, p + "_X", false, "X-", "\uE84d"), 
                    ManualPad.S(2, 1, p + "_X", true, "X+", "\uE84c"),
                    ManualPad.S(1, 0, p + "_Z", right,  right ? "Z+" : "Z-", "\uE851"),
                    ManualPad.S(1, 2, p + "_Z", !right, right ? "Z-" : "Z+", "\uE850") 
                }
            });

            g.Pads.Add(new ManualPad("Y")
            {
                Slots = 
                {
                    ManualPad.S(0, 0, p + "_Y", false, "Y-", "\uE84d"), 
                    ManualPad.S(2, 0, p + "_Y", true, "Y+", "\uE84c") 
                }
            });

            g.Pads.Add(new ManualPad("Rxyz")
            {
                Slots = 
                {
                    ManualPad.S(1, 0, p + "_Rx", false, "Rx-", "\uE851"), 
                    ManualPad.S(1, 2, p + "_Rx", true, "Rx+", "\uE850"),
                    ManualPad.S(0, 1, p + "_Ry", false, "Ry-", "\uE84d"), 
                    ManualPad.S(2, 1, p + "_Ry", true, "Ry+", "\uE84c"),
                    ManualPad.S(0, 0, p + "_Rz", false, "Rz-", "\ue82f"), 
                    ManualPad.S(0, 2, p + "_Rz", true, "Rz+", "\ue86e") 
                }
            });

            return g;
        }
    }
}
