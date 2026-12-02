using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Input;
using System.Windows;

namespace DM.Motion.Manual.Views
{
    /// <summary>
    /// 点动按钮的按下/抬起行为。按下时捕获鼠标，所以不管鼠标移到哪里再松开都能收到"抬起"；
    /// 控件卸载、被禁用（例如急停后分组变灰）时也补发"抬起"，保证连续点动一定会停。只响应左键。
    /// </summary>
    /// <summary>
    /// 点动按钮的按下/抬起行为。按下时捕获鼠标，所以不管鼠标移到哪里再松开都能收到"抬起"；
    /// 控件卸载、被禁用（例如急停后分组变灰）时也补发"抬起"，保证连续点动一定会停。只响应左键。
    /// </summary>
    public static class JogPress
    {
        public static readonly DependencyProperty CommandProperty =
            DependencyProperty.RegisterAttached("Command", typeof(ICommand), typeof(JogPress), new PropertyMetadata(null, OnChanged));
        private static readonly DependencyProperty DownProperty =
            DependencyProperty.RegisterAttached("Down", typeof(bool), typeof(JogPress));

        public static ICommand GetCommand(DependencyObject d) { return (ICommand)d.GetValue(CommandProperty); }
        public static void SetCommand(DependencyObject d, ICommand v) { d.SetValue(CommandProperty, v); }

        private static void OnChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
        {
            var b = d as UIElement;
            if (b == null || e.OldValue != null) return;           // 只挂一次事件
            b.PreviewMouseLeftButtonDown += (s, a) =>
            {
                var el = (UIElement)s;
                if ((bool)el.GetValue(DownProperty)) return;
                el.SetValue(DownProperty, true);
                el.CaptureMouse();
                Fire(el, ButtonPressState.Down);
            };
            b.PreviewMouseLeftButtonUp += (s, a) => Release((UIElement)s);
            b.LostMouseCapture += (s, a) => Release((UIElement)s);
            var fe = d as FrameworkElement;
            if (fe != null)
            {
                fe.Unloaded += (s, a) => Release(fe);
                fe.IsEnabledChanged += (s, a) => { if (!fe.IsEnabled) Release(fe); };
            }
        }

        private static void Release(UIElement el)
        {
            if (!(bool)el.GetValue(DownProperty)) return;           // 每次按下只发一次抬起
            el.SetValue(DownProperty, false);
            if (el.IsMouseCaptured) el.ReleaseMouseCapture();
            Fire(el, ButtonPressState.Up);
        }

        private static void Fire(UIElement el, ButtonPressState state)
        {
            var c = GetCommand(el);
            if (c != null && c.CanExecute(state)) c.Execute(state);
        }
    }
}
