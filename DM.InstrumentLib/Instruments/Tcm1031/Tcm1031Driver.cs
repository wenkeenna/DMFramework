using Prism.Events;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.Tcm1031
{
    /// <summary>TCM1031 串口协议。只负责收发，不记日志、不做业务。</summary>
    public sealed class Tcm1031Driver : IDisposable
    {
        private const int ReadDelayMs = 100;
        private static readonly Encoding Enc = Encoding.UTF8;
        private static readonly Regex ValuePattern = new Regex(@"=([-+]?\d+(?:\.\d+)?)@");

        private readonly object _sync = new object();
        private SerialPort _port;

        // ───── 连接 ─────
        public bool Connect(string com)
        {
            lock (_sync)
            {
                if (_port != null && _port.IsOpen) return true;

                var port = new SerialPort(com, 57600, Parity.None, 8, StopBits.One)
                {
                    Encoding = Enc,
                    ReadTimeout = 500,
                    WriteTimeout = 500
                };

                port.Open();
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

        // ───── 指令 ─────
        public void SetTemp(double temp)
            => Send("TC1:TCADJUSTTEMP=" + temp.ToString(CultureInfo.InvariantCulture) + "@0\r");

        public void Start() => Send("TC1:TCSW=1@0\r");
        public void Stop() => Send("TC1:TCSW=0@0\r");

        public double GetTargetTemp() => Query("TC1:TCADJUSTTEMP?@0\r");
        public double ReadTemp() => Query("TC1:TCACTTEMP?@0\r");

        // ───── 收发 ─────
        private void Send(string cmd)
        {
            lock (_sync) { Require().Write(cmd); }
        }

        /// <summary>查询类指令：发完等 100ms 读响应，解析 "=xx.x@"。没响应返回 NaN。</summary>
        private double Query(string cmd)
        {
            lock (_sync)
            {
                SerialPort p = Require();

                if (p.BytesToRead > 0) p.DiscardInBuffer();

                p.Write(cmd);
                Thread.Sleep(ReadDelayMs);

                if (p.BytesToRead <= 0) return double.NaN;

                string resp = p.ReadExisting().Trim();
                Match m = ValuePattern.Match(resp);
                if (!m.Success) return double.NaN;

                double v;
                return double.TryParse(m.Groups[1].Value, NumberStyles.Float,
                                       CultureInfo.InvariantCulture, out v) ? v : double.NaN;
            }
        }

        private SerialPort Require()
        {
            if (_port == null || !_port.IsOpen)
                throw new InvalidOperationException("TCM1031 串口未打开");
            return _port;
        }

        public void Dispose() { Disconnect(); }
    }
}
