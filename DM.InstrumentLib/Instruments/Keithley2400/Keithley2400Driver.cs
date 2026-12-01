using DM.InstrumentLib.Core;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO.Ports;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.Keithley2400
{
    public class Keithley2400Driver
    {
        private readonly object _ioLock = new object();
        private SerialPort _serialPort;
        private bool _isSimulation;
        private bool _simOutputOn;
        private SourceMode _simMode = SourceMode.Voltage;
        private double _simSetVal;

        public bool Connect(string resourceName)
        {
            lock (_ioLock)
            {
                Disconnect();
                if (string.IsNullOrWhiteSpace(resourceName)) return false;

                if (resourceName.StartsWith("SIM", StringComparison.OrdinalIgnoreCase))
                {
                    _isSimulation = true;
                    return true;
                }

                ParseSerialConfig(resourceName, out string portName, out int baudRate);
                _serialPort = new SerialPort(portName, baudRate, Parity.None, 8, StopBits.One)
                {
                    NewLine = "\r", // Keithley 2400 串口默认终止符通常为 CR (\r)
                    ReadTimeout = 2000,
                    WriteTimeout = 2000,
                    Encoding = Encoding.ASCII,
                    DtrEnable = true,
                    RtsEnable = true
                };

                _serialPort.Open();
                _serialPort.DiscardInBuffer();
                _serialPort.DiscardOutBuffer();

                string idn = Query("*IDN?");
                if (string.IsNullOrWhiteSpace(idn))
                {
                    Disconnect();
                    throw new TimeoutException($"串口 {portName} 打开成功，但 Keithley 2400 未响应");
                }

                WriteLine("*CLS");
                // 配置 2400 :READ? 仅返回电压和电流两项，避免解析5项冗长字符串
                WriteLine(":FORM:ELEM VOLT,CURR");
                return true;
            }
        }

        public void Disconnect()
        {
            lock (_ioLock)
            {
                _isSimulation = false;
                if (_serialPort != null)
                {
                    try { if (_serialPort.IsOpen) _serialPort.Close(); }
                    finally { _serialPort.Dispose(); _serialPort = null; }
                }
            }
        }

        public string GetIdn()
        {
            lock (_ioLock)
            {
                return _isSimulation
                    ? "KEITHLEY INSTRUMENTS INC.,MODEL 2400,1234567,C32 (SIM)"
                    : Query("*IDN?").Trim();
            }
        }

        public void SetSourceMode(SourceMode mode)
        {
            lock (_ioLock)
            {
                _simMode = mode;
                if (_isSimulation) return;

                // Keithley 2400 语法：无 :MODE
                if (mode == SourceMode.Voltage)
                {
                    WriteLine(":SOUR:FUNC VOLT");
                    WriteLine(":SENS:FUNC 'CURR'");
                }
                else
                {
                    WriteLine(":SOUR:FUNC CURR");
                    WriteLine(":SENS:FUNC 'VOLT'");
                }
            }
        }

        public void SetSourceOutput(SourceMode mode, double targetValue, double complianceLimit)
        {
            lock (_ioLock)
            {
                _simMode = mode;
                _simSetVal = targetValue;
                if (_isSimulation) return;

                string val = targetValue.ToString("G", CultureInfo.InvariantCulture);
                string lim = complianceLimit.ToString("G", CultureInfo.InvariantCulture);

                if (mode == SourceMode.Voltage)
                {
                    WriteLine(":SOUR:FUNC VOLT");
                    WriteLine(":SOUR:VOLT:MODE FIXED");
                    WriteLine($":SOUR:VOLT:LEV {val}");
                    WriteLine($":SENS:CURR:PROT {lim}");
                }
                else
                {
                    WriteLine(":SOUR:FUNC CURR");
                    WriteLine(":SOUR:CURR:MODE FIXED");
                    WriteLine($":SOUR:CURR:LEV {val}");
                    WriteLine($":SENS:VOLT:PROT {lim}");
                }
            }
        }

        public void SetOutputState(bool isOn)
        {
            lock (_ioLock)
            {
                _simOutputOn = isOn;
                if (_isSimulation) return;
                WriteLine(isOn ? ":OUTP ON" : ":OUTP OFF");
            }
        }

        public bool GetOutputState()
        {
            lock (_ioLock)
            {
                if (_isSimulation) return _simOutputOn;
                string resp = Query(":OUTP?").Trim();
                return resp == "1" || resp.Equals("ON", StringComparison.OrdinalIgnoreCase);
            }
        }

        public (double Voltage, double Current) MeasureOnce()
        {
            lock (_ioLock)
            {
                if (_isSimulation)
                {
                    if (!_simOutputOn) return (0.0, 0.0);
                    double noise = (new Random().NextDouble() - 0.5) * 0.001;
                    return _simMode == SourceMode.Voltage
                        ? (_simSetVal + noise, (_simSetVal / 100.0) + noise * 0.02)
                        : (_simSetVal * 100.0 + noise, _simSetVal + noise * 0.02);
                }

                // Keithley 2400 触发并读取当前点数据
                string resp = Query(":READ?").Trim();
                var parts = resp.Split(',');
                if (parts.Length >= 2 &&
                    double.TryParse(parts[0], NumberStyles.Float, CultureInfo.InvariantCulture, out double v) &&
                    double.TryParse(parts[1], NumberStyles.Float, CultureInfo.InvariantCulture, out double i))
                {
                    return (v, i);
                }
                throw new FormatException($"Keithley 2400 返回解析失败: '{resp}'");
            }
        }

        public void SetFourWire(bool enable)
        {
            lock (_ioLock)
            {
                if (_isSimulation) return;
                WriteLine(enable ? ":SYST:RSEN ON" : ":SYST:RSEN OFF");
            }
        }

        private void WriteLine(string scpi) => _serialPort.WriteLine(scpi);

        private string Query(string scpi)
        {
            _serialPort.DiscardInBuffer();
            _serialPort.WriteLine(scpi);
            return _serialPort.ReadLine();
        }

        private static void ParseSerialConfig(string resourceName, out string portName, out int baudRate)
        {
            var parts = resourceName.Trim().Split(':');
            portName = parts[0].ToUpperInvariant();
            baudRate = (parts.Length > 1 && int.TryParse(parts[1], out int b)) ? b : 9600; // 2400 默认常用 9600
        }

        public void Dispose() => Disconnect();
    }
}
