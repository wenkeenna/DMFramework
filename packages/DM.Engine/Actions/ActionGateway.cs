using DM.Core.Actions;
using DM.Core.Audit;
using DM.Core.Identity;
using DM.Core.Licensing;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Engine.Actions
{
    public sealed class ActionGateway : IActionGateway
    {
        private readonly ISafetyState _safety;
        private readonly ICurrentUser _user;
        private readonly IAuditService _audit;
        private readonly ILicenseService _license;
     
        public ActionGateway(ISafetyState safety, ICurrentUser user, IAuditService audit, ILicenseService  license)
        { _safety = safety; _user = user; _audit = audit; _license = license; }

        public Task RunAutoAsync(string action, string target, Func<Task> body)
        {
            _license.Require();

            var lic = _license;                      // 构造函数注入 ILicenseService（可为空：未装模块则不限制）
            if (lic != null && !lic.IsRunAllowed)
                throw new InvalidOperationException("软件授权不可用：" + lic.Message);
            CheckInterlock();
            return body();
        }

        public async Task RunManualAsync(string action, string target, AccessRole required, Func<Task> body, string detail = null)
        {
            _license.Require();


            if (_user.Role < required)
            {
                _audit.Record(AuditCategory.Operation, action, target, result: AuditResult.Denied, detail: "权限不足，需要 " + required);
                throw new UnauthorizedAccessException("权限不足：" + action + " 需要 " + required + " 及以上角色。");
            }
            try { CheckInterlock(); }
            catch (Exception ex)
            {
                _audit.Record(AuditCategory.Operation, action, target, result: AuditResult.Denied, detail: ex.Message);
                throw;
            }
            try
            {
                await body();
                _audit.Record(AuditCategory.Operation, action, target, newValue: detail);
            }
            catch (OperationCanceledException)
            {
                _audit.Record(AuditCategory.Operation, action, target, newValue: detail, result: AuditResult.Failed, detail: "已取消");
                throw;
            }
            catch (Exception ex)
            {
                _audit.Record(AuditCategory.Operation, action, target, newValue: detail, result: AuditResult.Failed, detail: ex.Message);
                throw;
            }
        }

        private void CheckInterlock()
        { if (_safety.IsEmergencyStopped) throw new InvalidOperationException("急停状态，禁止动作：" + _safety.Reason); }
    }
}
