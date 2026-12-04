using DM.Core.Logging;
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.UvLamp
{
    /// <summary>
    /// UPS81B UV 灯串口协议。
    /// 帧：A5 5A 地址 长度 功能码 数据0 数据1 状态 CE EC（共 10 字节）
    /// 状态字节在帧尾前第 3 个位置，0x01 = 成功。
    /// 只负责收发，失败抛异常。
    /// </summary>
    public sealed class UvLampDriver : IDisposable
    {
        private const byte H1 = 0xA5, H2 = 0x5A, T1 = 0xCE, T2 = 0xEC, Addr = 0x00;
        private const int FrameLength = 10;
        private const int ResponseTimeoutMs = 300;

        private readonly object _sync = new object();
        private SerialPort _port;

        // ───────────────── 连接 ─────────────────

        public bool Connect(string resource)
        {
            lock (_sync)
            {
                if (_port != null && _port.IsOpen) return true;

                var port = new SerialPort(PortName(resource), 9600, Parity.None, 8, StopBits.One)
                {
                    ReadTimeout = 500,
                    WriteTimeout = 500
                };

                port.Open();
                _port = port;

                Thread.Sleep(100);                   // 等设备上电就绪

                if (!Handshake())
                {
                    Disconnect();
                    return false;
                }

                return true;
            }
        }

        public void Disconnect()
        {
            lock (_sync)
            {
                // 先发断开握手指令（失败也无所谓）
                try
                {
                    if (_port != null && _port.IsOpen)
                        SendFrame(new byte[] { H1, H2, Addr, 0x04, 0x04, 0x00, 0xCC, 0x00, T1, T2 });
                }
                catch (Exception) { }

                try { if (_port != null && _port.IsOpen) _port.Close(); } catch (Exception) { }
                try { _port?.Dispose(); } catch (Exception) { }
                _port = null;
            }
        }

        // ───────────────── 业务指令 ─────────────────

        /// <summary>按位掩码开关通道：bit0=CH1 … bit7=CH8。</summary>
        public void SetChannels(byte mask)
        {
            Execute(new byte[] { H1, H2, Addr, 0x04, 0x02, 0xFF, mask, 0x00, T1, T2 });
        }

        /// <summary>设置单通道强度（0~100）。</summary>
        public void SetIntensity(int channel, int value)
        {
            if (channel < 1 || channel > 8)
                throw new ArgumentOutOfRangeException(nameof(channel), "UV 通道必须是 1~8");

            if (value < 0 || value > 100)
                throw new ArgumentOutOfRangeException(nameof(value), "UV 强度必须是 0~100");

            Execute(new byte[]
            {
                H1, H2, Addr, 0x04, 0x82,
                (byte)(channel - 1), (byte)value, 0x00,
                T1, T2
            });
        }

        /// <summary>读 8 通道开关状态。</summary>
        public bool[] ReadLightStates()
        {
            byte[] resp = Execute(new byte[] { H1, H2, Addr, 0x04, 0x4C, 0xFF, 0x00, 0x00, T1, T2 });

            byte stateByte = resp[6];
            var states = new bool[8];
            for (int i = 0; i < 8; i++) states[i] = (stateByte & (1 << i)) != 0;
            return states;
        }

        /// <summary>读通道温度（℃）。</summary>
        public int ReadTemperature(int channel)
        {
            if (channel < 1 || channel > 8)
                throw new ArgumentOutOfRangeException(nameof(channel), "UV 通道必须是 1~8");

            byte[] resp = Execute(new byte[]
            {
                H1, H2, Addr, 0x04, 0x44,
                (byte)(channel - 1), 0x00, 0x00,
                T1, T2
            });

            return resp[6];
        }

        // ───────────────── 握手 ─────────────────

        private bool Handshake()
        {
            try
            {
                byte[] resp = SendFrame(
                    new byte[] { H1, H2, Addr, 0x04, 0x01, 0x00, 0xCC, 0x00, T1, T2 });

                return resp != null && resp.Length >= FrameLength &&
                       resp[resp.Length - 3] == 0x01;
            }
            catch (Exception)
            {
                return false;
            }
        }

        // ───────────────── 收发 ─────────────────

        /// <summary>发一帧并校验状态；非 0x01 抛异常。</summary>
        private byte[] Execute(byte[] frame)
        {
            byte[] resp = SendFrame(frame);

            if (resp == null || resp.Length < FrameLength)
                throw new TimeoutException("UV 灯无响应");

            byte status = resp[resp.Length - 3];
            if (status != 0x01)
                throw new InvalidOperationException("UV 灯返回失败，状态 0x" + status.ToString("X2"));

            return resp;
        }

        /// <summary>发一帧，按帧头/帧尾截取完整响应；超时返回 null。</summary>
        private byte[] SendFrame(byte[] frame)
        {
            lock (_sync)
            {
                SerialPort p = Require();

                p.DiscardInBuffer();
                p.Write(frame, 0, frame.Length);

                var buffer = new List<byte>(FrameLength);
                var sw = Stopwatch.StartNew();

                while (sw.ElapsedMilliseconds < ResponseTimeoutMs)
                {
                    if (p.BytesToRead > 0)
                    {
                        var chunk = new byte[p.BytesToRead];
                        int n = p.Read(chunk, 0, chunk.Length);
                        for (int i = 0; i < n; i++) buffer.Add(chunk[i]);

                        if (TryExtractFrame(buffer, out byte[] complete)) return complete;
                    }

                    Thread.Sleep(1);
                }

                return null;
            }
        }

        /// <summary>从累积缓冲区里找出 A5 5A … CE EC 的完整帧。</summary>
        private static bool TryExtractFrame(List<byte> buffer, out byte[] frame)
        {
            frame = null;

            int start = -1;
            for (int i = 0; i + 1 < buffer.Count; i++)
                if (buffer[i] == H1 && buffer[i + 1] == H2) { start = i; break; }

            if (start < 0) return false;

            int end = -1;
            for (int i = start + FrameLength - 2; i + 1 < buffer.Count; i++)
                if (buffer[i] == T1 && buffer[i + 1] == T2) { end = i + 1; break; }

            if (end < 0) return false;

            frame = new byte[end - start + 1];
            buffer.CopyTo(start, frame, 0, frame.Length);
            return true;
        }

        private SerialPort Require()
        {
            if (_port == null || !_port.IsOpen)
                throw new InvalidOperationException("UV 灯串口未打开");

            return _port;
        }

        /// <summary>兼容 "COM7" 和 "COM7:9600" 两种写法（波特率由协议固定）。</summary>
        private static string PortName(string resource)
        {
            if (string.IsNullOrWhiteSpace(resource))
                throw new ArgumentException("串口资源为空", nameof(resource));

            int i = resource.IndexOf(':');
            return (i > 0 ? resource.Substring(0, i) : resource).Trim();
        }

        public void Dispose() { Disconnect(); }
    }
}
