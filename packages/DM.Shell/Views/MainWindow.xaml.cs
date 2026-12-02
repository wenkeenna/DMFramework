using AvalonDock.Layout;
using DM.Core.Common;
using DM.Core.Shell;
using DM.Shell.ViewModels;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.IO;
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
using System.Windows.Shapes;

namespace DM.Shell.Views
{
    /// <summary>
    /// MainWindow.xaml 的交互逻辑
    /// </summary>
    public partial class MainWindow : Window
    {
        private readonly DockHost _host;
        public MainWindow(IRegionManager regions, IDockLayoutProfile profile, AppPaths paths)
        {
            InitializeComponent();
            _host = new DockHost(DockMgr, profile, paths);
            Loaded += (s, e) =>
            {
                _host.Initialize();
                BuildViewMenu();
                RegionManager.UpdateRegions();
                regions.RequestNavigate("TaskListRegion", "TaskListView");
            };


            BtnMin.Click += (s, e) => { this.WindowState = WindowState.Minimized; };
        }

        private void BuildViewMenu()
        {
            int i = 0;
            foreach (DockPanelSpec p in _host.Panels)
            {
                string id = p.Id;
                var item = new MenuItem { Header = p.Title };
                item.Click += (s, e) => _host.Show(id);
                ViewMenu.Items.Insert(i++, item);                 // 面板项在前，审计日志、重置布局在后
            }
            if (i > 0) ViewMenu.Items.Insert(i, new Separator());
        }

        private void ResetLayout_Click(object s, RoutedEventArgs e)
        {
            if (MessageBox.Show("恢复为默认布局？", "重置布局", MessageBoxButton.OKCancel) == MessageBoxResult.OK) _host.Reset();
        }

        protected override void OnClosing(CancelEventArgs e)
        {
            e.Cancel = true;
            var vm = DataContext as MainWindowViewModel;
            if (vm != null && !vm.ConfirmExit()) return;
            _host.Save();
            Hide();
            if (vm != null) vm.Exit(); else Environment.Exit(0);
        }

        private void Button_Click(object sender, RoutedEventArgs e)
        {
         
            var vm = DataContext as MainWindowViewModel;
            if (vm != null && !vm.ConfirmExit()) return;
            _host.Save();
            Hide();
            if (vm != null) vm.Exit(); else Environment.Exit(0);
        }
    }
}
