using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Core.Charts
{
    public interface IChartService
    {
        string Id { get; }
        /// <summary>开始一次新的采集：清空旧数据，指定通道名（1/2/4/8 个都行）。channels 为空则按 Add 的值个数自动建 CH1、CH2…</summary>
        void Begin(string title, string xLabel, string yLabel, IReadOnlyList<string> channels);
        /// <summary>追加一个 X 对应各通道的值。线程安全，永不抛异常。值个数少于通道数的补空，多出的忽略。</summary>
        void Add(double x, params double[] values);
        /// <summary>竖直标记线，如峰值位置。</summary>
        void AddMarker(string name, double x);
        void Clear();
    }

    public interface IChartRegistry
    {
        /// <summary>按 ID 取图表。没声明时返回"空图表"（所有调用无效果，只记一次警告），不会让耦合流程因为绘图失败中断。</summary>
        IChartService Get(string id);
        bool TryGet(string id, out IChartService chart);
        IReadOnlyList<string> Ids { get; }
    }

    public sealed class ChartDef
    {
        public ChartDef(string id, string title, int maxPoints = 50000) { Id = id; Title = title; MaxPoints = maxPoints; }
        public string Id { get; }
        public string Title { get; }
        public int MaxPoints { get; }          // 超过后丢弃最早的 10%
    }

    /// <summary>主程序声明要几张图表。</summary>
    public interface IChartProfile { IReadOnlyList<ChartDef> Charts { get; } }
}
