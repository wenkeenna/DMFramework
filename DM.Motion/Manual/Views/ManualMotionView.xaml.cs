using DM.Motion.Manual.ViewModels;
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

namespace DM.Motion.Manual.Views
{
    /// <summary>
    /// ManualMotionView.xaml 的交互逻辑
    /// </summary>
    public partial class ManualMotionView : UserControl
    {

        public ManualMotionView()
        {
            InitializeComponent();


            IsVisibleChanged += (s, e) =>
            {
                var vm = DataContext as ManualMotionViewModel;
                if (vm == null) return;
                if (IsVisible) vm.StartPolling(); else vm.StopPolling();
            };

        }
    }
}
