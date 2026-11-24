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
    ///     <MyNamespace:DmButton/>
    ///
    /// </summary>
    /// <summary>带状态的按钮：OutStatus 为 true 时 SecondaryBackground 取 OnBrush（默认绿），否则 OffBrush（默认红）。状态只由数据驱动，控件不回写。</summary>
    public class DmButton : Button
    {
        static DmButton() { DefaultStyleKeyProperty.OverrideMetadata(typeof(DmButton), new FrameworkPropertyMetadata(typeof(DmButton))); }

        public static readonly DependencyProperty CornerRadiusProperty =
            DependencyProperty.Register(nameof(CornerRadius), typeof(CornerRadius), typeof(DmButton), new PropertyMetadata(new CornerRadius(0)));
        public static readonly DependencyProperty IconProperty =
            DependencyProperty.Register(nameof(Icon), typeof(string), typeof(DmButton), new PropertyMetadata("\uF013"));
        public static readonly DependencyProperty OutStatusProperty =
            DependencyProperty.Register(nameof(OutStatus), typeof(bool), typeof(DmButton), new PropertyMetadata(false, (d, e) => ((DmButton)d).Apply()));
        public static readonly DependencyProperty OnBrushProperty =
            DependencyProperty.Register(nameof(OnBrush), typeof(Brush), typeof(DmButton), new PropertyMetadata(Brushes.Green, (d, e) => ((DmButton)d).Apply()));
        public static readonly DependencyProperty OffBrushProperty =
            DependencyProperty.Register(nameof(OffBrush), typeof(Brush), typeof(DmButton), new PropertyMetadata(Brushes.Red, (d, e) => ((DmButton)d).Apply()));
        private static readonly DependencyPropertyKey SecondaryBackgroundKey =
            DependencyProperty.RegisterReadOnly(nameof(SecondaryBackground), typeof(Brush), typeof(DmButton), new PropertyMetadata(Brushes.Red));
        public static readonly DependencyProperty SecondaryBackgroundProperty = SecondaryBackgroundKey.DependencyProperty;

        public CornerRadius CornerRadius { get { return (CornerRadius)GetValue(CornerRadiusProperty); } set { SetValue(CornerRadiusProperty, value); } }
        public string Icon { get { return (string)GetValue(IconProperty); } set { SetValue(IconProperty, value); } }
        public bool OutStatus { get { return (bool)GetValue(OutStatusProperty); } set { SetValue(OutStatusProperty, value); } }
        public Brush OnBrush { get { return (Brush)GetValue(OnBrushProperty); } set { SetValue(OnBrushProperty, value); } }
        public Brush OffBrush { get { return (Brush)GetValue(OffBrushProperty); } set { SetValue(OffBrushProperty, value); } }
        public Brush SecondaryBackground { get { return (Brush)GetValue(SecondaryBackgroundProperty); } }

        public DmButton() { Apply(); }
        private void Apply() { SetValue(SecondaryBackgroundKey, OutStatus ? OnBrush : OffBrush); }
    }
}
