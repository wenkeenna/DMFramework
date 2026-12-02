using DM.Core.Actions;
using DM.Core.Audit;
using DM.Core.Events;
using DM.Core.Identity;
using Prism.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Motion.Sequence
{
    /// <summary>软件急停与解除。外部急停按钮由 ExternalEmergencyStopMonitor 发同一个事件，状态统一在 ISafetyState。</summary>
    public sealed class EStopService
    {
        public static readonly AccessRole ResetRole = AccessRole.Engineer;
        private readonly IEventAggregator _ea; private readonly ISafetyState _safety;
        private readonly ICurrentUser _user; private readonly IAuditService _audit;

        public EStopService(IEventAggregator ea, ISafetyState safety, ICurrentUser user, IAuditService audit)
        { _ea = ea; _safety = safety; _user = user; _audit = audit; }

        public bool IsActive => _safety.IsEmergencyStopped;

        public void Trigger(string reason)
        {
            _audit.Record(AuditCategory.Operation, "EmergencyStop", "software", detail: reason);
            _ea.GetEvent<EmergencyStopEvent>().Publish(new EmergencyStopMessage { IsActive = true, Reason = reason });
        }

        /// <summary>解除需要工程师权限；返回 null 成功，否则错误文字。</summary>
        public string Reset()
        {
            if (_user.Role < ResetRole)
            {
                _audit.Record(AuditCategory.Operation, "ResetEmergency", "software", result: AuditResult.Denied, detail: "需要 " + ResetRole);
                return "解除急停需要工程师及以上权限。";
            }
            _audit.Record(AuditCategory.Operation, "ResetEmergency", "software");
            _ea.GetEvent<EmergencyStopEvent>().Publish(new EmergencyStopMessage { IsActive = false, Reason = "手动解除" });
            return null;
        }
    }
}
