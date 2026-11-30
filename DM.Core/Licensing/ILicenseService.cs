using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Core.Licensing
{
    public enum LicenseState { Valid, Missing, Invalid, WrongMachine, Expired, ClockTampered }

    public interface ILicenseService
    {
        LicenseState State { get; }
        string Message { get; }
        string MachineCode { get; }
        System.DateTime? ExpireDate { get; }
        string Customer { get; }
        int DaysLeft { get; }                  // 未授权或已过期为 0
        bool IsRunAllowed { get; }             // 允许运行任务、手动运动
        bool Has(string feature);
        string Import(string filePath);        // 返回 null 成功，否则错误文字

        void Require();            // 不允许运行时抛 LicenseException
        void RequireFeature(string feature);

        event System.EventHandler Changed;
    }

 

}
