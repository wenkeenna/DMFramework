using DM.Core.Common;
using DM.Core.Data;
using DM.Engine.TaskList;
using DM.TrayMap.Services;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.TrayMap.Tasks
{
    /// <summary>
    /// 托盘取点：取指定托盘的下一个点位，把 X/Y 写进数据容器。
    /// 每执行一次，该托盘的取料索引自动 +1；点被标记为已占用。
    /// </summary>
    public sealed class GetTrayPointTaskType : JsonTaskType<GetTrayPointData>
    {
        public const string TypeKey = "tray-point";

        public GetTrayPointTaskType()
            : base(TypeKey, "托盘取点", "托盘", "GetTrayPointEditorView",
                   "取托盘下一个点位坐标，写入数据容器")
        {
        }

        protected override string Check(GetTrayPointData d)
        {
            if (string.IsNullOrWhiteSpace(d.TrayId))
                return "托盘不能为空。";

            string r, c;

            if (!DataKey.TrySplit((d.XKey ?? "").Trim(), out r, out c))
                return "X 输出键格式应为 Root.Child。";

            if (!DataKey.TrySplit((d.YKey ?? "").Trim(), out r, out c))
                return "Y 输出键格式应为 Root.Child。";

            return null;
        }

        protected override async Task RunAsync(GetTrayPointData d, IRunContext ctx, CancellationToken ct)
        {
            ITrayGridService trays = ctx.Get<ITrayGridService>();
            IDataContainer data = ctx.Get<IDataContainer>();

            ct.ThrowIfCancellationRequested();

            double x, y;
            try
            {
                var p = trays.GetNextPointCoordinates(d.TrayId);
                x = p.X;
                y = p.Y;
            }
            catch (Exception ex)
            {
                throw new InvalidOperationException("托盘 " + d.TrayId + " 取点失败：" + ex.Message, ex);
            }

            data.Set(d.XKey.Trim(), x, DataScope.Runtime);
            data.Set(d.YKey.Trim(), y, DataScope.Runtime);

            ctx.Log("托盘 " + d.TrayId + " → X=" + x.ToString("F3", CultureInfo.InvariantCulture)
                    + ", Y=" + y.ToString("F3", CultureInfo.InvariantCulture)
                    + " → " + d.XKey + "/" + d.YKey);

            await Task.CompletedTask;
        }

        protected override string Describe(GetTrayPointData d)
        {
            return d.TrayId + " → " + d.XKey + " / " + d.YKey;
        }
    }
}
