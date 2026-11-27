using System;
using System.Collections.Generic;
using System.Linq;
using System.Management;
using System.Security.Cryptography;
using System.Text;
using System.Threading.Tasks;

namespace DM.Licensing
{
    public static class MachineId
    {
        public static string Get()
        {
            string raw = Q("Win32_BaseBoard", "SerialNumber") + "|" + Q("Win32_Processor", "ProcessorId") + "|" + Q("Win32_DiskDrive", "SerialNumber", "MediaType LIKE 'Fixed%'");
            using (var sha = SHA256.Create())
            {
                string hex = string.Concat(sha.ComputeHash(Encoding.UTF8.GetBytes(raw)).Select(b => b.ToString("X2")));
                string s = hex.Substring(0, 20);
                return string.Join("-", Enumerable.Range(0, 5).Select(i => s.Substring(i * 4, 4)));
            }
        }

        private static string Q(string cls, string prop, string where = null)
        {
            try
            {
                string sql = "SELECT " + prop + " FROM " + cls + (where == null ? "" : " WHERE " + where);
                using (var s = new ManagementObjectSearcher(sql))
                    foreach (ManagementBaseObject o in s.Get())
                    { string v = Convert.ToString(o[prop]); if (!string.IsNullOrWhiteSpace(v)) return v.Trim(); }
            }
            catch (Exception) { }
            return "";
        }
    }
}
