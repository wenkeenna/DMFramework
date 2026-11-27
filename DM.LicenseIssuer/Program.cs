using Standard.Licensing;
using Standard.Licensing.Security.Cryptography;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.LicenseIssuer
{
    internal class Program
    {
        static void Main(string[] args)
        {
            // 1) 第一次：生成密钥对，公钥写进 LicenseService.PublicKey
            //var gen = KeyGenerator.Create();
            //var pair = gen.GenerateKeyPair();
            //File.WriteAllText("private.key", pair.ToEncryptedPrivateKeyString("私钥保护口令"));
            //File.WriteAllText("public.key", pair.ToPublicKeyString());


            string privateKey = File.ReadAllText("private.key");
            var lic = License.New()
                .WithUniqueIdentifier(Guid.NewGuid())
                .As(LicenseType.Standard)
                .ExpiresAt(new DateTime(2027, 12, 31, 23, 59, 59))
                .WithAdditionalAttributes(new Dictionary<string, string> { { "Machine", "客户给你的机器码" } })
                .WithProductFeatures(new Dictionary<string, string> { { "Vision", "1" } })   // 可选功能项
                .LicensedTo("客户名称", "contact@x.com")
                .CreateAndSignWithPrivateKey(privateKey, "私钥保护口令");
            File.WriteAllText("license.lic", lic.ToString());


        }
    }
}
