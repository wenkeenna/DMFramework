using DM.Motion.Tasks;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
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

namespace DM.Motion.TaskEditors
{
    /// <summary>
    /// IoPhaseEditor.xaml 的交互逻辑
    /// </summary>
    public partial class IoPhaseEditor : UserControl
    {
        static DependencyProperty Reg<T>(string n) { return DependencyProperty.Register(n, typeof(T), typeof(IoPhaseEditor)); }
        public static readonly DependencyProperty TitleProperty = Reg<string>("Title");
        public static readonly DependencyProperty StepsProperty = Reg<ObservableCollection<IoStep>>("Steps");
        public static readonly DependencyProperty SelectedProperty = Reg<IoStep>("Selected");
        public static readonly DependencyProperty AddCommandProperty = Reg<ICommand>("AddCommand");
        public static readonly DependencyProperty RemoveCommandProperty = Reg<ICommand>("RemoveCommand");
        public static readonly DependencyProperty OutputOptionsProperty = Reg<IEnumerable<string>>("OutputOptions");
        public static readonly DependencyProperty InputOptionsProperty = Reg<IEnumerable<string>>("InputOptions");

        public string Title { get { return (string)GetValue(TitleProperty); } set { SetValue(TitleProperty, value); } }
        public ObservableCollection<IoStep> Steps { get { return (ObservableCollection<IoStep>)GetValue(StepsProperty); } set { SetValue(StepsProperty, value); } }
        public IoStep Selected { get { return (IoStep)GetValue(SelectedProperty); } set { SetValue(SelectedProperty, value); } }
        public ICommand AddCommand { get { return (ICommand)GetValue(AddCommandProperty); } set { SetValue(AddCommandProperty, value); } }
        public ICommand RemoveCommand { get { return (ICommand)GetValue(RemoveCommandProperty); } set { SetValue(RemoveCommandProperty, value); } }
        public IEnumerable<string> OutputOptions { get { return (IEnumerable<string>)GetValue(OutputOptionsProperty); } set { SetValue(OutputOptionsProperty, value); } }
        public IEnumerable<string> InputOptions { get { return (IEnumerable<string>)GetValue(InputOptionsProperty); } set { SetValue(InputOptionsProperty, value); } }
     
        public IoPhaseEditor()
        {
            InitializeComponent();
        }
    }
}
