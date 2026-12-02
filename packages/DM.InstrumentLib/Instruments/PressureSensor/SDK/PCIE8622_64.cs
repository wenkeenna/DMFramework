using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading.Tasks;

namespace DM.InstrumentLib.Instruments.PressureSensor.SDK
{
    public partial class PCIE8622_64
    {
        //***********************************************************
        // 用于AD采集的参数结构
        public struct PCIE8622_PARA_AD
        {
            public Int32 ADMode;            // AD模式选择(连续/分组方式)
            public Int32 FirstChannel;      // 首通道[0,31]
            public Int32 LastChannel;       // 末通道[0,31],要求末通道必须大于或等于首通道
            public Int32 Frequency;         // 采集频率,单位为Hz
            public Int32 InputRange;		// 模拟量输入量程范围
            public Int32 GroupInterval;     // 分组时的组间间隔(单位：微秒)[1, 419430]
            public Int32 LoopsOfGroup;	    // 组内循环次数[1, 65535]
            public Int32 Gains;				// 增益设置
            public Int32 TriggerMode;       // 触发模式选择
            public Int32 TriggerSource;		// 触发源选择
            public Int32 TriggerType;		// 触发类型选择(边沿触发/电平触发)
            public Int32 TrigLevelVolt;     // 触发电平(0mV -- +10000mV)
            public Int32 TriggerDir;		// 触发方向选择(正向/负向触发)
            public Int32 ClockSource;		// 时钟源选择(内/外时钟源)
            public Int32 bClockOutput;      // 允许时钟输出到CLKOUT,=TRUE:允许时钟输出, =FALSE:禁止时钟输出
            public Int32 GroundingMode;     // 接地方式（单端或双端选择）
        }
        // AD硬件参数PCIE8622_PARA_AD中的ADMode所使用工作模式选项
        public const Int32 PCIE8622_ADMODE_SEQUENCE = 0x00; // 连续采样
        public const Int32 PCIE8622_ADMODE_GROUP = 0x01; // 分组采样

        //***********************************************************
        // AD硬件参数PCIE8622_PARA_AD中的InputRange模拟量输入范围所使用的选项
        public const Int32 PCIE8622_INPUT_N10000_P10000mV = 0x00; // ±10000mV
        public const Int32 PCIE8622_INPUT_N5000_P5000mV = 0x01; // ±5000mV
        public const Int32 PCIE8622_INPUT_N2500_P2500mV = 0x02; // ±2500mV
        public const Int32 PCIE8622_INPUT_0_P10000mV = 0x03; // 0～10000mV
        public const Int32 PCIE8622_INPUT_0_P5000mV = 0x04; // 0～5000mV

        //***********************************************************
        // AD参数PCIE8622_PARA_AD中的Gains使用的硬件增益选项
        public const Int32 PCIE8622_GAINS_1MULT = 0x00; // 1倍增益
        public const Int32 PCIE8622_GAINS_2MULT = 0x01; // 2倍增益
        public const Int32 PCIE8622_GAINS_5MULT = 0x02; // 4倍增益
        public const Int32 PCIE8622_GAINS_10MULT = 0x03; // 8倍增益

        //***********************************************************
        // AD硬件参数PCIE8622_PARA_AD中的TriggerMode成员变量所使用触发模式选项
        public const Int32 PCIE8622_TRIGMODE_SOFT = 0x00; // 软件触发(属于内触发)
        public const Int32 PCIE8622_TRIGMODE_POST = 0x01; // 硬件后触发(属于外触发)

        //***********************************************************
        // AD硬件参数PCIE8622_PARA_AD中的TriggerSource成员变量所使用触发模式选项
        public const Int32 PCIE8622_TRIGSRC_ATR = 0x00; // ATR
        public const Int32 PCIE8622_TRIGSRC_DTR = 0x01; // DTR

        // AD硬件参数PCIE8622_PARA_AD中的TriggerType触发类型所使用的选项
        public const Int32 PCIE8622_TRIGTYPE_EDGE = 0x00; // 边沿触发
        public const Int32 PCIE8622_TRIGTYPE_PULSE = 0x01; // 电平触发

        //***********************************************************
        // AD硬件参数PCIE8622_PARA_AD中的TriggerDir触发方向所使用的选项
        public const Int32 PCIE8622_TRIGDIR_NEGATIVE = 0x00; // 负向触发(低电平/下降沿触发)
        public const Int32 PCIE8622_TRIGDIR_POSITIVE = 0x01; // 正向触发(高电平/上升沿触发)
        public const Int32 PCIE8622_TRIGDIR_POSIT_NEGAT = 0x02; // 正负向触发(高/低电平或上升/下降沿触

        //***********************************************************
        // AD硬件参数PCIE8622_PARA_AD中的ClockSource时钟源所使用的选项
        public const Int32 PCIE8622_CLOCKSRC_IN = 0x00; // 内部时钟
        public const Int32 PCIE8622_CLOCKSRC_OUT = 0x01; // 外部时钟

        // AD硬件参数PCIE8622_PARA_AD中的bClockOutput成员变量所使用内部和外部时钟源选项
        public const Int32 PCIE8622_CLOCKOUT_DISABLE = 0x00; // 禁止本卡上的自带时钟向外输出
        public const Int32 PCIE8622_CLOCKOUT_ENABLE = 0x01; // 允许本卡上的自带时钟向外输出

        //***********************************************************
        // AD硬件参数PCIE8622_PARA_AD中的GroundingMode使用的模拟信号接地方式选项
        public const Int32 PCIE8622_GNDMODE_SE = 0x00;  // 单端方式(SE:Single end)
        public const Int32 PCIE8622_GNDMODE_DI = 0x01;  // 双端方式(DI:Differential)

        //*************************************************************************************
        // 用于AD采样的实际硬件参数
        public struct PCIE8622_STATUS_AD
        {
            public Int32 bNotEmpty;         // 板载FIFO存储器的非空标志，=TRUE非空， = FALSE 空
            public Int32 bHalf;             // 板载FIFO存储器的半满标志，=TRUE半满以上， = FALSE 半满以下
            public Int32 bOverflow;         // 板载FIFO存储器的溢出标志，= TRUE已发生溢出， = FALSE　未发生溢出
        }

        public const Int32 MAX_SEGMENT_COUNT = 64;
        public struct PCIE8622_STATUS_DMA
        {
            public Int32 iCurSegmentID;         // 当前段缓冲ID,表示DMA正在传输的缓冲区段
            public Int32 bSegmentSts0;
            public Int32 bSegmentSts1;
            public Int32 bSegmentSts2;
            public Int32 bSegmentSts3;
            public Int32 bSegmentSts4;
            public Int32 bSegmentSts5;
            public Int32 bSegmentSts6;
            public Int32 bSegmentSts7;
            public Int32 bSegmentSts8;
            public Int32 bSegmentSts9;
            public Int32 bSegmentSts10;
            public Int32 bSegmentSts11;
            public Int32 bSegmentSts12;
            public Int32 bSegmentSts13;
            public Int32 bSegmentSts14;
            public Int32 bSegmentSts15;
            public Int32 bSegmentSts16;
            public Int32 bSegmentSts17;
            public Int32 bSegmentSts18;
            public Int32 bSegmentSts19;
            public Int32 bSegmentSts20;
            public Int32 bSegmentSts21;
            public Int32 bSegmentSts22;
            public Int32 bSegmentSts23;
            public Int32 bSegmentSts24;
            public Int32 bSegmentSts25;
            public Int32 bSegmentSts26;
            public Int32 bSegmentSts27;
            public Int32 bSegmentSts28;
            public Int32 bSegmentSts29;
            public Int32 bSegmentSts30;
            public Int32 bSegmentSts31;
            public Int32 bSegmentSts32;
            public Int32 bSegmentSts33;
            public Int32 bSegmentSts34;
            public Int32 bSegmentSts35;
            public Int32 bSegmentSts36;
            public Int32 bSegmentSts37;
            public Int32 bSegmentSts38;
            public Int32 bSegmentSts39;
            public Int32 bSegmentSts40;
            public Int32 bSegmentSts41;
            public Int32 bSegmentSts42;
            public Int32 bSegmentSts43;
            public Int32 bSegmentSts44;
            public Int32 bSegmentSts45;
            public Int32 bSegmentSts46;
            public Int32 bSegmentSts47;
            public Int32 bSegmentSts48;
            public Int32 bSegmentSts49;
            public Int32 bSegmentSts50;
            public Int32 bSegmentSts51;
            public Int32 bSegmentSts52;
            public Int32 bSegmentSts53;
            public Int32 bSegmentSts54;
            public Int32 bSegmentSts55;
            public Int32 bSegmentSts56;
            public Int32 bSegmentSts57;
            public Int32 bSegmentSts58;
            public Int32 bSegmentSts59;
            public Int32 bSegmentSts60;
            public Int32 bSegmentSts61;
            public Int32 bSegmentSts62;
            public Int32 bSegmentSts63;
            public Int32 bBufferOverflow;       // 返回溢出状态
        }


        //***********************************************************
        // 用于计数器CNT的参数结构
        // 硬件参数ControlMode控制字模式选项
        public const Int32 PCIE8622_GATEMODE_POSITIVE_0 = 0x00;     // COUNTER:GATE高电平时计数，低电平时停止计数，计数时重新写入初值，按初值计数
                                                                    // 计数结束产生中断：写入初值开始计数时OUT开始为0，当计数到0时OUT为1

        public const Int32 PCIE8622_GATEMODE_RISING_1 = 0x01;       // COUNTER:GATE上边沿触发计数，计数中出现GATE上升沿重新装入初值计数
                                                                    // 可编程单拍脉冲：当写入初值时OUT为1，当开始计数时OUT为0，当计数到0时OUT再次为1

        public const Int32 PCIE8622_GATEMODE_POSITIVE_2 = 0x02;     // COUNTER:GATE高电平时计数，低电平时停止计数，计数时重新写入初值，按初值计数
                                                                    // 频率发生器：计数期间OUT为1，计数到0后输出一个周期的0，并重新装入计数值计数

        public const Int32 PCIE8622_GATEMODE_POSITIVE_3 = 0x03;     // COUNTER:GATE高电平时计数，低电平时停止计数，计数时重新写入初值，按初值计数
                                                                    // 方波发生器：计数期间OUT为1，计数到0后输出一个周期的0，并重新装入计数值计数

        public const Int32 PCIE8622_GATEMODE_POSITIVE_4 = 0x04;     // COUNTER:GATE高电平时计数，低电平时停止计数，计数时重新写入初值，按初值计数
                                                                    // 软件触发选通：写入初值OUT为1， 计数结束OUT输出一个周期低电平信号

        public const Int32 PCIE8622_GATEMODE_RISING_5 = 0x05;       // COUNTER:GATE上边沿触发计数，计数中出现GATE上升沿重新装入初值计数
                                                                    // 硬件触发选通：写入初值OUT为1， 计数结束OUT输出一个周期低电平信号

        //######################## 设备对象管理函数 #################################

        [DllImport("PCIE8622_64.DLL")]
        public static extern IntPtr PCIE8622_CreateDevice(Int32 DeviceLgcID);     // 用逻辑号创建设备对象
        [DllImport("PCIE8622_64.DLL")]
        public static extern Int32 PCIE8622_GetDeviceCount(IntPtr hDevice); // 取得设备总台数
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_ListDeviceDlg(IntPtr hDevice); // 以对话框窗体方式列表系统当中的所有的该PCI设备
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_ReleaseDevice(IntPtr hDevice); // 仅释放设备对象

        //####################### AD数据读取函数 #################################
        // 适于大多数普通用户，这些接口最简单、最快捷、最可靠，让用户不必知道设备
        // 低层复杂的硬件控制协议和繁多的软件控制编程，仅用下面的初始化设备和读取
        // AD数据两个函数便能轻松高效地实现高速、连续的数据采集
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_ADCalibration(            // 设备校准.		
                                         IntPtr hDevice);   // 设备对象

        // AD程序查询方式函数
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_InitDeviceProAD(      // 初始化设备，当返回TRUE后,设备即准备就绪.
                                     IntPtr hDevice,            // 设备对象,它由CreateDevice函数创建
                                      ref PCIE8622_PARA_AD pADPara); // 硬件参数, 它仅在此函数中决定硬件状态
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_StartDeviceProAD(     // 在初始化之后，启动设备
                                     IntPtr hDevice);       // 设备对象句柄,它由CreateDevice函数创建
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_ReadDeviceProAD_Npt(  // 当AD标志有效时，用此函数读取设备上的AD数据(程序非空方式)
                                     IntPtr hDevice,            // 设备句柄,它由CreateDevice函数创建
                                     Int32[] ADBuffer,      // 接受原始AD数据的用户缓冲区
                                     Int32 nReadSizeWords,  // 相对于偏移点后读入的数据长度(字)
                                     ref Int32 nRetSizeWords);   // 返回实际读取的长度(字)
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_GetDevStatusProAD(        // 在AD采样过程中取得设备的各种状态,返回值表示函数是否成功
                                     IntPtr hDevice,            // 设备句柄,它由CreateDevice函数创建
                                     ref PCIE8622_STATUS_AD pADStatus); // AD的各种信息结构体
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_ReadDeviceProAD_Half( // 当AD标志有效时，用此函数读取设备上的AD数据(程序半满方式)
                                     IntPtr hDevice,            // 设备句柄,它由CreateDevice函数创建
                                     Int32[] ADBuffer,      // 接受原始AD数据的用户缓冲区
                                     Int32 nReadSizeWords,  // 相对于偏位点后读入的数据长度(字)
                                     ref Int32 nRetSizeWords);  // 返回实际读取的长度(字)
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_StopDeviceProAD(      // 在启动设备之后，暂停设备
                                    IntPtr hDevice);        // 设备对象句柄,它由CreateDevice函数创建
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_ReleaseDeviceProAD(       // 关闭AD设备,禁止传输,且释放资源
                                     IntPtr hDevice);       // 设备句柄,它由CreateDevice函数创建

        //##################### AD数据读取函数(DMA方式)(上层用户函数) ###########################
        // AD直接内存(DMA)方式函数
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_InitDeviceDmaAD(      // 初始化设备，当返回TRUE后,设备即准备就绪.
                                     IntPtr hDevice,            // 设备对象,它由CreateDevice函数创建
                                     IntPtr hDmaEvent,      // DMA事件句柄,它由CreateSystemEvent创建
                                     Int32[] ADBuffer,      // 用户缓冲区,最好为两维数组
                                     Int32 nReadSizeWords,  // 每次DMA时,用户从指定缓冲应读取的实际长度(要小于或等于nSegmentSizeWords)
                                     Int32 nSegmentCount,       // 缓冲分段的数量,取值范围为2-128
                                     Int32 nSegmentSizeWords,   // 缓冲区分段的段长(必须等于FIFO半满长度)
                                     ref PCIE8622_PARA_AD pADPara);// 硬件参数, 它仅在此函数中决定硬件状态
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_StartDeviceDmaAD(     // 在初始化之后，启动设备
                                     IntPtr hDevice);       // 设备对象句柄,它由CreateDevice函数创建
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_GetDevStatusDmaAD(        // 在AD采样过程中取得DMA的有关状态,返回值表示函数是否成功
                                     IntPtr hDevice,            // 设备句柄,它由CreateDevice函数创建
                                     ref PCIE8622_STATUS_DMA pDMAStatus); // 获得的DMA工作状态
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_SetDevStatusDmaAD(        // 在AD采样过程中设置DMA的有关状态,返回值表示函数是否成功
                                     IntPtr hDevice,            // 设备句柄,它由CreateDevice函数创建
                                     Int32 iClrBufferID);       // 要清除的缓冲区ID,将其置为0
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_StopDeviceDmaAD(      // 在启动设备之后，暂停设备
                                    IntPtr hDevice);        // 设备对象句柄,它由CreateDevice函数创建
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_ReleaseDeviceDmaAD(       // 关闭AD设备,禁止传输,且释放资源
                                     IntPtr hDevice);       // 设备句柄,它由CreateDevice函数创建

        //##################### AD的硬件参数操作函数 ###########################
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_SaveParaAD(IntPtr hDevice, ref PCIE8622_PARA_AD pADPara); // 将当前的AD采样参数保存至系统中
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_LoadParaAD(IntPtr hDevice, ref PCIE8622_PARA_AD pADPara); // 将AD采样参数从系统中读出
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_ResetParaAD(IntPtr hDevice, ref PCIE8622_PARA_AD pADPara); // 将AD采样参数恢复至出厂默认值

        //##################### 计数器控制函数 ##########################
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_SetDeviceCNT(                 // 初始化计数器
                                         IntPtr hDevice,            // 设备句柄
                                         UInt32 ContrlMode,         // 计数器控制模式
                                         UInt32 CNTVal);            // 计数初值[0, 0xFFFFFFFF]
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_GetDeviceCNT(                 // 取得各路计数器的当前计数值
                                         IntPtr hDevice,            // 设备对象句柄,它由CreateDevice函数创建
                                         ref UInt32 pCNTVal);           // 返回计数值[0, 0xFFFFFFFF]

        //####################### 数字I/O输入输出函数 #################################
        // 用户可以使用WriteRegisterULong和ReadRegisterULong等函数直接控制寄存器进行I/O
        // 输入输出，但使用下面两个函数更省事，它不需要您关心寄存器分配和位操作等，而只
        // 需象VB等语言的属性操作那么简单地实现各开关量通道的控制。
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_SetDeviceDO(                      // 输出开关量状态
                                         IntPtr hDevice,                // 设备句柄								        
                                         Byte[] bDOSts);            // 开关状态										
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_GetDeviceDI(                      // 取得开关量状态     
                                         IntPtr hDevice,                // 设备句柄								        
                                         Byte[] bDISts);            // 开关状态
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_RetDeviceDO(                      // 回读开关量输出状态
                                         IntPtr hDevice,                // 设备对象句柄,它由CreateDevice函数创建        
                                         Byte[] bDOSts);            // 获得开关输出状态(注意: 必须定义为8个字节元素的数组)

        //################# 内存映射寄存器直接操作及读写函数 ########################
        // 适用于用户对本设备更直接、更特殊、更低层、更复杂的控制。比如根据特殊的
        // 控制对象需要特殊的控制流程和控制效率时，则用户可以使用这些接口予以实现。
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_GetDeviceBar(         // 取得指定的指定设备寄存器组BAR地址
                                     IntPtr hDevice,            // 设备对象句柄,它由CreateDevice函数创建
                                     ref UInt16[] pbPCIBar);    // 返回PCI BAR所有地址,具体PCI BAR中有多少可用地址请看硬件说明书
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_WriteRegisterByte(        // 往指定寄存器空间位置写入单节字数据
                                     IntPtr hDevice,            // 设备对象句柄,它由CreateDevice函数创建
                                     ref UInt16 pbLinearAddr,       // 指定寄存器的线性基地址,它等于GetDeviceAddr中的pbLinearAddr参数返回值
                                     UInt32 OffsetBytes,        // 相对于线性基地址基地址的偏移位置(字节)
                                     Byte Value);           // 往指定地址写入单字节数据（其地址由线性基地址和偏移位置决定）
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_WriteRegisterWord(        // 写双字节数据（其余同上）
                                     IntPtr hDevice,
                                     ref UInt16 pbLinearAddr,
                                     UInt32 OffsetBytes,
                                     UInt16 Value);
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_WriteRegisterULong(       // 写四节字数据（其余同上）
                                     IntPtr hDevice,
                                     ref UInt16 pbLinearAddr,
                                     UInt32 OffsetBytes,
                                     UInt32 Value);
        [DllImport("PCIE8622_64.DLL")]
        public static extern Byte PCIE8622_ReadRegisterByte(        // 读入单字节数据（其余同上）
                                     IntPtr hDevice,
                                     ref UInt16 pbLinearAddr,
                                     UInt32 OffsetBytes);
        [DllImport("PCIE8622_64.DLL")]
        public static extern UInt16 PCIE8622_ReadRegisterWord(      // 读入双字节数据（其余同上）
                                     IntPtr hDevice,
                                     ref UInt16 pbLinearAddr,
                                     UInt32 OffsetBytes);
        [DllImport("PCIE8622_64.DLL")]
        public static extern UInt32 PCIE8622_ReadRegisterULong(     // 读入四字节数据（其余同上）
                                     IntPtr hDevice,
                                     ref UInt16 pbLinearAddr,
                                     UInt32 OffsetBytes);

        //################# I/O端口直接操作及读写函数 ########################
        // 适用于用户对本设备更直接、更特殊、更低层、更复杂的控制。比如根据特殊的
        // 控制对象需要特殊的控制流程和控制效率时，则用户可以使用这些接口予以实现。
        // 但这些函数主要适用于传统设备，如ISA总线、并口、串口等设备，不能用于本PCI设备
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_WritePortByte(            // 8位写端口
                                     IntPtr hDevice,            // 设备句柄(由CreateDevice创建)
                                     ref UInt16 pPort,              // 端口地址
                                     Byte Value);           // 写出的8位整型数据
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_WritePortWord(IntPtr hDevice, ref UInt16 pPort, UInt16 Value);
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_WritePortULong(IntPtr hDevice, ref UInt16 pPort, UInt32 Value);
        [DllImport("PCIE8622_64.DLL")]
        public static extern Byte PCIE8622_ReadPortByte(IntPtr hDevice, ref UInt16 pPort);
        [DllImport("PCIE8622_64.DLL")]
        public static extern UInt16 PCIE8622_ReadPortWord(IntPtr hDevice, ref UInt16 pPort);
        [DllImport("PCIE8622_64.DLL")]
        public static extern UInt32 PCIE8622_ReadPortULong(IntPtr hDevice, ref UInt16 pPort);
        // 如果您要在用户模式下，直接访问硬件端口，请安装并使用ISA\CommUser下的驱动ReadPortByteEx等函数

        //########################### 附加操作函数 ######################################
        [DllImport("PCIE8622_64.DLL")]
        public static extern IntPtr PCIE8622_CreateSystemEvent(); // 创建内核事件对象，供InitDeviceDmaAD和VB子线程等函数使用
        [DllImport("PCIE8622_64.DLL")]
        public static extern Boolean PCIE8622_ReleaseSystemEvent(IntPtr hEvent); // 释放内核事件对象



        // 本卡可以支持的各种FIFO存储器的长度(点)
        public const Int32 FIFO_IDT7202_LENGTH = 1024;
        public const Int32 FIFO_IDT7203_LENGTH = 2048;
        public const Int32 FIFO_IDT7204_LENGTH = 4096;
        public const Int32 FIFO_IDT7205_LENGTH = 8192;
        public const Int32 FIFO_IDT7206_LENGTH = 16384;
        public const Int32 FIFO_IDT7207_LENGTH = 32768;


    }
}
