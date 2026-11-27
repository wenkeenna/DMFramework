using DM.Core.Common;
using DM.Core.Licensing;
using DM.Core.Logging;
using Standard.Licensing;
using Standard.Licensing.Validation;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Licensing
{
    public sealed class LicenseService : ILicenseService
    {
        /// <summary>签发工具生成的公钥（Base64），编译进软件；私钥绝不放这里。</summary>
        public const string PublicKey = "MFkwEwYHKoZIzj0CAQYIKoZIzj0DAQcDQgAE1U6VvQ2hVyZXyWJnmuBdZgzppCisgXEE9LG+nl7craxnI78Vdbph5acR9WzdcqcQYjeglcVZjjnUyWuxw90ypQ==";

        private readonly AppPaths _paths; private readonly IAppLogger _log;
        private License _lic;

        public LicenseService(AppPaths paths, IAppLogger log) { _paths = paths; _log = log; Refresh(); }

        public event EventHandler Changed;
        public LicenseState State { get; private set; }
        public string Message { get; private set; } = "";
        public string MachineCode { get; } = MachineId.Get();
        public DateTime? ExpireDate => _lic == null ? (DateTime?)null : _lic.Expiration;
        public string Customer => _lic == null ? "" : _lic.Customer.Name;
        public int DaysLeft => State != LicenseState.Valid ? 0 : Math.Max(0, (int)Math.Ceiling((_lic.Expiration - DateTime.Now).TotalDays));
        public bool IsRunAllowed => State == LicenseState.Valid;
        public bool Has(string f) { return State == LicenseState.Valid && _lic.ProductFeatures.Contains(f); }

        private string File_ => Path.Combine(_paths.Config, "license.lic");
        private string StampFile => Path.Combine(_paths.Config, ".lic-stamp");

        public string Import(string path)
        {
            try
            {
                string xml = File.ReadAllText(path);
                var l = License.Load(xml);
                string err = Check(l);
                if (err != null) return err;
                File.WriteAllText(File_, xml);
                Refresh();
                return null;
            }
            catch (Exception ex) { return "授权文件无法读取：" + ex.Message; }
        }

        public void Refresh()
        {
            _lic = null;
            if (!File.Exists(File_)) { Set(LicenseState.Missing, "未找到授权文件，请导入 license.lic。"); return; }
            try
            {
                var l = License.Load(File.ReadAllText(File_));
                string err = Check(l);
                if (err != null) { Set(Classify(l, err), err); return; }
                _lic = l;
                if (!TouchStamp()) { Set(LicenseState.ClockTampered, "检测到系统时间被回拨，请校准时间。"); return; }
                Set(LicenseState.Valid, DaysLeft <= 14 ? "授权将在 " + DaysLeft + " 天后到期。" : "");
            }
            catch (Exception ex) { _log.Error("授权读取失败", ex); Set(LicenseState.Invalid, "授权文件损坏：" + ex.Message); }
        }

        private string Check(License l)
        {
            var fails = l.Validate()
                .Signature(PublicKey)
                .AssertValidLicense().ToList();
            if (fails.Count > 0) return "授权签名无效（文件被修改或不是本软件的授权）。";
            if (!string.Equals(l.AdditionalAttributes.Get("Machine"), MachineCode, StringComparison.OrdinalIgnoreCase))
                return "授权与本机不匹配（机器码 " + MachineCode + "）。";
            if (l.Expiration < DateTime.Now) return "授权已于 " + l.Expiration.ToString("yyyy-MM-dd") + " 到期。";
            return null;
        }

        private LicenseState Classify(License l, string err)
        {
            if (err.StartsWith("授权签名")) return LicenseState.Invalid;
            if (err.StartsWith("授权与本机")) return LicenseState.WrongMachine;
            _lic = l;                                       // 过期时仍展示客户和到期日
            return LicenseState.Expired;
        }

        /// <summary>记录最近一次运行时间；当前时间早于记录（超过 5 分钟容差）视为回拨。</summary>
        private bool TouchStamp()
        {
            try
            {
                DateTime last = DateTime.MinValue;
                if (File.Exists(StampFile) && long.TryParse(File.ReadAllText(StampFile), out long t)) last = new DateTime(t, DateTimeKind.Utc);
                DateTime now = DateTime.UtcNow;
                if (last > now.AddMinutes(5)) return false;
                if (now > last) File.WriteAllText(StampFile, now.Ticks.ToString());
            }
            catch (Exception) { }
            return true;
        }

        private void Set(LicenseState s, string m) { State = s; Message = m; Changed?.Invoke(this, EventArgs.Empty); }
    }
}
