using Microsoft.Win32;
using System;
using System.Collections.Generic;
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
using System.Windows.Navigation;
using System.Windows.Shapes;

namespace DM.Charts
{
    /// <summary>
    /// ChartView.xaml 的交互逻辑
    /// </summary>
    public partial class ChartView : UserControl
    {

        public static readonly DependencyProperty ChartIdProperty = DependencyProperty.Register(nameof(ChartId), typeof(string), typeof(ChartView),
         new PropertyMetadata("", (d, e) => { var v = (ChartView)d; if (v.IsLoaded) v.Attach(); }));
        public string ChartId { get { return (string)GetValue(ChartIdProperty); } set { SetValue(ChartIdProperty, value); } }

        private ChartViewModel _vm;
        private int _run = -1;


        public ChartView()
        {
            InitializeComponent();
        }
        private void Attach()
        {
            Detach();
            if (ChartHost.Registry == null) return;                       // 设计器、或没加载图表模块
            ChartService svc = ChartHost.Registry.Find(ChartId);
            if (svc == null)
            {
                Hint.Text = "图表 “" + ChartId + "” 没有声明（主程序的 IChartProfile 里加上）。";
                Hint.Visibility = Visibility.Visible; return;
            }
            Hint.Visibility = Visibility.Collapsed;
            _vm = new ChartViewModel(svc); DataContext = _vm; _run = -1;
            _vm.RenderRequested += Draw;
            _vm.Start();
        }

        private void Detach() { if (_vm != null) { _vm.RenderRequested -= Draw; _vm.Stop(); _vm = null; } }

        private void Draw(ChartSnapshot s)
        {
            try
            {
                var plt = Wp.Plot;
                plt.Clear();
                plt.Title(s.Title); plt.XLabel(s.XLabel); plt.YLabel(s.YLabel);
                int labelled = 0;
                for (int c = 0; c < s.Y.Length; c++)
                {
                    if (_vm.IsHidden(c)) continue;
                    var xs = new System.Collections.Generic.List<double>(); var ys = new System.Collections.Generic.List<double>();
                    for (int i = 0; i < s.X.Length; i++)             // 空值（NaN）的点不画
                        if (!double.IsNaN(s.Y[c][i]) && !double.IsNaN(s.X[i]) && !double.IsInfinity(s.Y[c][i])) { xs.Add(s.X[i]); ys.Add(s.Y[c][i]); }
                    if (xs.Count == 0) continue;
                    bool few = xs.Count <= 300;                      // 点少时画出数据点，点多时只画线
                    var sc = plt.AddScatter(xs.ToArray(), ys.ToArray(), color: ChartPalette.Color(c), lineWidth: 1.5f,
                                            markerSize: few ? 4f : 1f, markerShape: few ? ScottPlot.MarkerShape.filledCircle : ScottPlot.MarkerShape.none);
                    sc.Label = s.Names[c]; labelled++;
                }
                foreach (ChartMarker m in s.Markers)
                {
                    var line = plt.AddVerticalLine(m.X, System.Drawing.Color.Red, 1f, ScottPlot.LineStyle.Dash);
                    line.Label = m.Name; if (m.Name.Length > 0) labelled++;
                }
                plt.Legend(labelled > 0);
                plt.Grid(true, color: System.Drawing.Color.LightGray);
                if (_vm.AutoScale || s.Run != _run) plt.AxisAuto();         // 新一次采集总是重新适应；关了自动缩放则保持用户的视图
                _run = s.Run;
                Wp.Refresh();
            }
            catch (Exception) { /* 绘图失败不能影响界面和采集 */ }
        }

        private void ExportCsv_Click(object sender, RoutedEventArgs e)
        {
            if (_vm == null || !_vm.HasData) { MessageBox.Show("还没有数据。", "图表"); return; }
            var dlg = new SaveFileDialog { Filter = "CSV 文件|*.csv", FileName = Name_() + ".csv" };
            if (dlg.ShowDialog() != true) return;
            try { File.WriteAllText(dlg.FileName, _vm.Csv(), new UTF8Encoding(true)); }       // 带 BOM，Excel 打开中文不乱码
            catch (Exception ex) { MessageBox.Show("导出失败：" + ex.Message, "图表"); }
        }

        private void SaveImage_Click(object sender, RoutedEventArgs e)
        {
            var dlg = new SaveFileDialog { Filter = "PNG 图片|*.png", FileName = Name_() + ".png" };
            if (dlg.ShowDialog() != true) return;
          
            try { Wp.Plot.SaveFig(dlg.FileName); }
            catch (Exception ex)
            {
                MessageBox.Show("保存图片失败：" + ex.Message, "图表");
            }
        }
        private void Fit_Click(object sender, RoutedEventArgs e)
        {
            Wp.Plot.AxisAuto(); Wp.Refresh();
        }

        private void Clear_Click(object sender, RoutedEventArgs e)
        {
            if (_vm != null) _vm.Clear();
        }

        private void Toggle_Click(object sender, RoutedEventArgs e)
        {
            var cb = (CheckBox)sender; var t = cb.DataContext as ChannelToggle; if (t != null && _vm != null) _vm.SetVisible(t.Index, cb.IsChecked == true);
        }


        private string Name_()
        { return string.Concat(ChartId.Where(c => Array.IndexOf(System.IO.Path.GetInvalidFileNameChars(), c) < 0)) + "_" + DateTime.Now.ToString("yyyyMMdd_HHmmss"); }

    }
}
