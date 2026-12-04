using DM.Core.Logging;
using System;
using System.Collections.Generic;
using System.IO.Ports;
using System.IO;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.Dc65
{
    /// <summary>
    /// DC65 光源串口协议。
    /// 帧格式：'$' + 命令(1) + 通道(1) + 数据(3 位十六进制) + XOR 校验(2 位)  = 8 字符
    /// 应答：'&' = ACK；读强度时返回 8 字符完整帧。
    /// 只负责收发，失败抛异常。
    /// </summary>
    public sealed class Dc65Driver : IDisposable
    {
        private readonly object _sync = new object();
        private SerialPort _port;

        // ───────────────── 连接 ─────────────────

        public bool Connect(string portName)
        {
            lock (_sync)
            {
                if (_port != null && _port.IsOpen) return true;

                var port = new SerialPort(portName, 9600, Parity.None, 8, StopBits.One)
                {
                    Encoding = Encoding.ASCII,
                    ReadTimeout = 800,
                    WriteTimeout = 800
                };

                port.Open();
                port.DiscardInBuffer();
                port.DiscardOutBuffer();

                _port = port;
                return true;
            }
        }

        public void Disconnect()
        {
            lock (_sync)
            {
                try { if (_port != null && _port.IsOpen) _port.Close(); } catch (Exception) { }
                try { _port?.Dispose(); } catch (Exception) { }
                _port = null;
            }
        }

        // ───────────────── 业务指令 ─────────────────

        public void LightOn(int channel) { Ack('1', channel, 0); }
        public void LightOff(int channel) { Ack('2', channel, 0); }
        public void SetBrightness(int channel, int value) { Ack('3', channel, value); }
        public void SetMode(int channel, int mode) { Ack('8', channel, mode); }
        public void SetStrobeTime(int channel, int value) { Ack('9', channel, value); }
        public void TriggerStrobe(int channel) { Ack('7', channel, 0); }

     
        /// <summary>读通道当前亮度（0~0xFFF）。命令 '4'。</summary>
        public int ReadBrightness(int channel)
        {
            string response = Exchange(BuildFrame('4', channel, 0), expectFrame: true);

            ValidateFrame(response);

            return Convert.ToInt32(response.Substring(3, 3), 16);
        }

        // ───────────────── 收发 ─────────────────

        private void Ack(char command, int channel, int data)
        {
            string response = Exchange(BuildFrame(command, channel, data), expectFrame: false);

            if (response != "&")
                throw new InvalidOperationException("DC65 应答异常：" + (response ?? "无响应"));
        }

        private string Exchange(string frame, bool expectFrame)
        {
            lock (_sync)
            {
                SerialPort p = Require();

                p.DiscardInBuffer();
                p.DiscardOutBuffer();
                p.Write(frame);

                int first;
                try { first = p.ReadChar(); }
                catch (TimeoutException) { return null; }

                char lead = (char)first;
                if (lead == '&') return "&";
                if (!expectFrame) return lead.ToString();

                var remain = new char[7];
                int offset = 0;

                while (offset < remain.Length)
                {
                    int n = p.Read(remain, offset, remain.Length - offset);
                    if (n <= 0) return null;
                    offset += n;
                }

                return "$" + new string(remain);
            }
        }

        // ───────────────── 帧 ─────────────────

        private static string BuildFrame(char command, int channel, int data)
        {
            if (channel < 1 || channel > 4)
                throw new ArgumentOutOfRangeException(nameof(channel), "DC65 通道必须是 1~4");

            if (data < 0 || data > 0xFFF)
                throw new ArgumentOutOfRangeException(nameof(data), "DC65 数据必须是 0~0xFFF");

            string payload = "$" + command + channel + data.ToString("X3");

            byte xor = 0;
            foreach (byte b in Encoding.ASCII.GetBytes(payload)) xor ^= b;

            return payload + xor.ToString("X2");
        }

        private static void ValidateFrame(string frame)
        {
            if (string.IsNullOrWhiteSpace(frame) || frame.Length != 8 || frame[0] != '$')
                throw new InvalidDataException("DC65 返回帧非法：" + (frame ?? "<null>"));

            string payload = frame.Substring(0, 6);
            string checksum = frame.Substring(6, 2).ToUpperInvariant();

            byte xor = 0;
            foreach (byte b in Encoding.ASCII.GetBytes(payload)) xor ^= b;

            if (checksum != xor.ToString("X2"))
                throw new InvalidDataException("DC65 校验失败：" + frame);
        }

        private SerialPort Require()
        {
            if (_port == null || !_port.IsOpen)
                throw new InvalidOperationException("DC65 串口未打开");

            return _port;
        }

        public void Dispose() { Disconnect(); }
    }
}
