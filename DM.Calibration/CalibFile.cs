using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Xml.Linq;

namespace DM.Calibration
{
    /// <summary>
    /// 与 OpenCV FileStorage 兼容：读取时按内容识别 XML（以 "&lt;" 开头）或 YAML（以 "%YAML" 开头），所以旧的 .calib 文件照常可读；
    /// 写出 OpenCV XML（OpenCV/Emgu 读取同样按内容识别，旧软件也能读）。读取时不依赖节点名，找到第一个 2×3 的 opencv-matrix 即可。
    /// </summary>
    public static class CalibFile
    {
        public static void Save(string path, AffineMatrix m)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("文件路径不能为空。");
            if (m == null) throw new ArgumentNullException("m");
            string dir = Path.GetDirectoryName(Path.GetFullPath(path));
            if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);

            string node = NodeName(path);
            string data = string.Join(" ", m.ToArray().Select(v => v.ToString("R", CultureInfo.InvariantCulture)));
            string xml = "<?xml version=\"1.0\"?>\r\n<opencv_storage>\r\n<" + node + " type_id=\"opencv-matrix\">\r\n  <rows>2</rows>\r\n  <cols>3</cols>\r\n  <dt>d</dt>\r\n  <data>\r\n    "
                         + data + "</data></" + node + ">\r\n</opencv_storage>\r\n";

            string tmp = path + ".tmp";                              // 先写临时文件再替换，写到一半断电不会损坏旧文件
            File.WriteAllText(tmp, xml, new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }

        public static AffineMatrix Load(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) throw new ArgumentException("文件路径不能为空。");
            if (!File.Exists(path)) throw new FileNotFoundException("标定文件不存在：" + path, path);
            string text = File.ReadAllText(path).TrimStart('\uFEFF', ' ', '\r', '\n', '\t');
            double[] v = text.StartsWith("<") ? ReadXml(text) : text.StartsWith("%YAML") || text.Contains("opencv-matrix") ? ReadYaml(text)
                         : Fail("无法识别的标定文件格式（应为 OpenCV 的 XML 或 YAML）：" + path);
            return new AffineMatrix(v[0], v[1], v[2], v[3], v[4], v[5]);
        }

        private static double[] ReadXml(string text)
        {
            var doc = XDocument.Parse(text);
            var node = doc.Descendants().FirstOrDefault(e => (string)e.Attribute("type_id") == "opencv-matrix");
            if (node == null) return Fail("标定文件里没有矩阵节点。");
            return Check((string)node.Element("rows"), (string)node.Element("cols"), (string)node.Element("data"));
        }

        private static double[] ReadYaml(string text)
        {
            var rows = Regex.Match(text, @"rows:\s*(\d+)"); var cols = Regex.Match(text, @"cols:\s*(\d+)");
            var data = Regex.Match(text, @"data:\s*\[(?<d>[^\]]*)\]", RegexOptions.Singleline);
            if (!rows.Success || !cols.Success || !data.Success) return Fail("标定文件内容不完整。");
            return Check(rows.Groups[1].Value, cols.Groups[1].Value, data.Groups["d"].Value);
        }

        private static double[] Check(string rows, string cols, string data)
        {
            if (rows == null || cols == null || data == null) return Fail("标定文件内容不完整。");
            if (rows.Trim() != "2" || cols.Trim() != "3") return Fail("标定矩阵应为 2×3，实际为 " + rows.Trim() + "×" + cols.Trim() + "。");
            string[] t = data.Split(new[] { ' ', ',', '\r', '\n', '\t' }, StringSplitOptions.RemoveEmptyEntries);
            if (t.Length != 6) return Fail("标定矩阵应有 6 个数值，实际 " + t.Length + " 个。");
            var v = new double[6];
            for (int i = 0; i < 6; i++)
                if (!double.TryParse(t[i], NumberStyles.Float, CultureInfo.InvariantCulture, out v[i])) return Fail("无法解析数值：" + t[i]);
            return v;
        }

        /// <summary>节点名取文件名；OpenCV 对节点名有字符限制，非 ASCII 字母数字时用固定名（读取不依赖节点名，所以不影响使用）。</summary>
        private static string NodeName(string path)
        {
            string n = Path.GetFileNameWithoutExtension(path) ?? "";
            bool ok = n.Length > 0 && (char.IsLetter(n[0]) && n[0] < 128 || n[0] == '_') && n.All(c => c < 128 && (char.IsLetterOrDigit(c) || c == '_' || c == '-'));
            return ok ? n : "calib";
        }

        private static double[] Fail(string m) { throw new InvalidDataException(m); }
    }
}
