using DM.Parameters.Models;
using DM.Parameters.ViewModels;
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

namespace DM.Parameters.Views
{
    /// <summary>
    /// ParameterPickerDialog.xaml 的交互逻辑
    /// </summary>
    public partial class ParameterPickerDialog : UserControl
    {
        public ParameterPickerDialog()
        {
            InitializeComponent();
        }

        private void TreeView_MouseDoubleClick(object sender, MouseButtonEventArgs e)
        {
            var vm = DataContext as ParameterPickerViewModel;
            if (vm != null && vm.Selected is ParamLeafNode) { vm.Choose(); e.Handled = true; }   // 双击叶子才返回；双击组只是展开
        }

        private void TreeView_SelectedItemChanged(object sender, RoutedPropertyChangedEventArgs<object> e)
        {
            var vm = DataContext as ParameterPickerViewModel; if (vm != null) vm.Selected = e.NewValue as ParamNode;
        }
    }
}
