using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Media.Imaging;
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace DM.UI.Controls
{
    /// <summary>
    /// 按照步骤 1a 或 1b 操作，然后执行步骤 2 以在 XAML 文件中使用此自定义控件。
    ///
    /// 步骤 1a) 在当前项目中存在的 XAML 文件中使用该自定义控件。
    /// 将此 XmlNamespace 特性添加到要使用该特性的标记文件的根
    /// 元素中:
    ///
    ///     xmlns:MyNamespace="clr-namespace:DM.UI.Controls"
    ///
    ///
    /// 步骤 1b) 在其他项目中存在的 XAML 文件中使用该自定义控件。
    /// 将此 XmlNamespace 特性添加到要使用该特性的标记文件的根
    /// 元素中:
    ///
    ///     xmlns:MyNamespace="clr-namespace:DM.UI.Controls;assembly=DM.UI.Controls"
    ///
    /// 您还需要添加一个从 XAML 文件所在的项目到此项目的项目引用，
    /// 并重新生成以避免编译错误:
    ///
    ///     在解决方案资源管理器中右击目标项目，然后依次单击
    ///     “添加引用”->“项目”->[浏览查找并选择此项目]
    ///
    ///
    /// 步骤 2)
    /// 继续操作并在 XAML 文件中使用控件。
    ///
    ///     <MyNamespace:DmStateLight/>
    ///
    /// </summary>
    /// <summary>状态灯：IsOn 为 true 显示 OnBrush（默认绿），否则 OffBrush（默认灰）。大小用 Width/Height 设置。</summary>
    public class DmStateLight : Control
    {
        static DmStateLight() { DefaultStyleKeyProperty.OverrideMetadata(typeof(DmStateLight), new FrameworkPropertyMetadata(typeof(DmStateLight))); }

        private static Brush Radial(Color a, Color b)
        {
            var g = new RadialGradientBrush { GradientOrigin = new Point(0.2, 0.2) };
            g.GradientStops.Add(new GradientStop(a, 0)); g.GradientStops.Add(new GradientStop(b, 1));
            g.Freeze(); return g;
        }
        private static Effect Shadow(Color c) { var e = new DropShadowEffect { BlurRadius = 3, ShadowDepth = 2, Color = c }; e.Freeze(); return e; }

        private static readonly Brush DefaultOn = Radial(Colors.LightGreen, (Color)ColorConverter.ConvertFromString("#2A9949"));
        private static readonly Brush DefaultOff = Radial(Colors.Gray, (Color)ColorConverter.ConvertFromString("#9E9E9E"));
        private static readonly Effect OnEffect = Shadow((Color)ColorConverter.ConvertFromString("#2A9949"));
        private static readonly Effect OffEffect = Shadow(Colors.Gray);

        public static readonly DependencyProperty IsOnProperty =
            DependencyProperty.Register(nameof(IsOn), typeof(bool), typeof(DmStateLight), new PropertyMetadata(false, (d, e) => ((DmStateLight)d).Apply()));
        public static readonly DependencyProperty OnBrushProperty =
            DependencyProperty.Register(nameof(OnBrush), typeof(Brush), typeof(DmStateLight), new PropertyMetadata(DefaultOn, (d, e) => ((DmStateLight)d).Apply()));
        public static readonly DependencyProperty OffBrushProperty =
            DependencyProperty.Register(nameof(OffBrush), typeof(Brush), typeof(DmStateLight), new PropertyMetadata(DefaultOff, (d, e) => ((DmStateLight)d).Apply()));

        public bool IsOn { get { return (bool)GetValue(IsOnProperty); } set { SetValue(IsOnProperty, value); } }
        public Brush OnBrush { get { return (Brush)GetValue(OnBrushProperty); } set { SetValue(OnBrushProperty, value); } }
        public Brush OffBrush { get { return (Brush)GetValue(OffBrushProperty); } set { SetValue(OffBrushProperty, value); } }

        public DmStateLight() { Width = 10; Height = 10; Apply(); }

        private void Apply()
        {
            Background = IsOn ? OnBrush : OffBrush;
            Effect = IsOn ? OnEffect : OffEffect;
        }
    }
}
