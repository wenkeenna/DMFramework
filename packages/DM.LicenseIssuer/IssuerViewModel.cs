using Prism.Commands;
using Prism.Mvvm;
using Standard.Licensing;
using Standard.Licensing.Security.Cryptography;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.LicenseIssuer
{
    public sealed class FeatureItem : BindableBase
    {
        private bool _on; public string Name { get; set; }
        public bool On { get { return _on; } set { SetProperty(ref _on, value); } }
    }

    public sealed class IssuerViewModel : BindableBase
    {
        private static readonly string Dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "DMLicenseIssuer");
        private string PrivFile => Path.Combine(Dir, "private.key");
        private string PubFile => Path.Combine(Dir, "public.key");
        private string LogFile => Path.Combine(Dir, "issued.csv");
        private string _customer = "", _email = "", _machine = "", _pass = "", _status = "", _pub = "";
        private DateTime _expire = DateTime.Today.AddYears(1);

        public IssuerViewModel()
        {
            Directory.CreateDirectory(Dir);
            Features = new[] { "Vision", "Coupling", "Instruments" }.Select(n => new FeatureItem { Name = n }).ToList();
            if (File.Exists(PubFile)) PublicKey = File.ReadAllText(PubFile);
            GenKeysCommand = new DelegateCommand(GenKeys);
            IssueCommand = new DelegateCommand(Issue);
            CopyPubCommand = new DelegateCommand(() => { if (PublicKey.Length > 0) System.Windows.Clipboard.SetText(PublicKey); });
        }

        public List<FeatureItem> Features { get; }
        public string Customer { get { return _customer; } set { SetProperty(ref _customer, value ?? ""); } }
        public string Email { get { return _email; } set { SetProperty(ref _email, value ?? ""); } }
        public string Machine { get { return _machine; } set { SetProperty(ref _machine, (value ?? "").Trim().ToUpperInvariant()); } }
        public DateTime Expire { get { return _expire; } set { SetProperty(ref _expire, value); } }
        public string Pass { get { return _pass; } set { SetProperty(ref _pass, value ?? ""); } }      // 私钥口令（界面用 PasswordBox 代码后置传入）
        public string PublicKey { get { return _pub; } private set { SetProperty(ref _pub, value ?? ""); } }
        public string Status { get { return _status; } private set { SetProperty(ref _status, value); } }
        public DelegateCommand GenKeysCommand { get; }
        public DelegateCommand IssueCommand { get; }
        public DelegateCommand CopyPubCommand { get; }

        private void GenKeys()
        {
            if (File.Exists(PrivFile) && System.Windows.MessageBox.Show("已有密钥对。重新生成会让此前签发的所有授权失效，确定吗？", "警告",
                System.Windows.MessageBoxButton.OKCancel, System.Windows.MessageBoxImage.Warning) != System.Windows.MessageBoxResult.OK) return;
            if (Pass.Length < 6) { Status = "私钥口令至少 6 位。"; return; }
            var pair = KeyGenerator.Create().GenerateKeyPair();
            File.WriteAllText(PrivFile, pair.ToEncryptedPrivateKeyString(Pass));
            PublicKey = pair.ToPublicKeyString();
            File.WriteAllText(PubFile, PublicKey);
            Status = "已生成。请备份 private.key（不能丢，不能给客户），把公钥复制到软件的 LicenseService.PublicKey。";
        }

        private void Issue()
        {
            if (!File.Exists(PrivFile)) { Status = "请先生成密钥对。"; return; }
            string m = Machine;
            if (m.Length != 24 || m.Count(c => c == '-') != 4) { Status = "机器码格式应为 XXXX-XXXX-XXXX-XXXX-XXXX。"; return; }
            if (Customer.Trim().Length == 0) { Status = "请填写客户名称。"; return; }
            if (Expire.Date <= DateTime.Today) { Status = "到期日必须晚于今天。"; return; }

            try
            {
                var feats = Features.Where(f => f.On).ToDictionary(f => f.Name, f => "1");
                var lic = Standard.Licensing.License.New().WithUniqueIdentifier(Guid.NewGuid()).As(LicenseType.Standard)
                    .ExpiresAt(Expire.Date.AddDays(1).AddSeconds(-1))
                    .WithAdditionalAttributes(new Dictionary<string, string> { { "Machine", m } })
                    .WithProductFeatures(feats).LicensedTo(Customer.Trim(), Email.Trim())
                    .CreateAndSignWithPrivateKey(File.ReadAllText(PrivFile), Pass);

                var dlg = new Microsoft.Win32.SaveFileDialog { Filter = "授权文件|*.lic", FileName = "license.lic" };
                if (dlg.ShowDialog() != true) return;
                File.WriteAllText(dlg.FileName, lic.ToString());
                File.AppendAllText(LogFile, string.Join(",", DateTime.Now.ToString("s"), Q(Customer), m, Expire.ToString("yyyy-MM-dd"), Q(string.Join("|", feats.Keys))) + "\r\n",
                                   new System.Text.UTF8Encoding(true));
                Status = "已签发：" + dlg.FileName;
            }
            catch (Exception ex) { Status = "签发失败（口令错误？）：" + ex.Message; }
        }

        private static string Q(string s) { return "\"" + (s ?? "").Replace("\"", "\"\"") + "\""; }
    }
}
