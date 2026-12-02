using DM.Core.Common;
using DM.Core.Shell;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;
using System.Windows;
using System.IO;
using AvalonDock;
using AvalonDock.Layout;
using AvalonDock.Layout.Serialization;

namespace DM.Shell
{
   // <summary>
   // 按 IDockLayoutProfile 构建 AvalonDock 布局，并按机型保存/恢复用户调整。
   // 面板内容是带 Prism 区域名的 ContentControl，所以各模块的 RegisterViewWithRegion 不用改。
   // </summary>
    public sealed class DockHost
    {
        private readonly DockingManager _dock;
        private readonly IDockLayoutProfile _profile;
        private readonly string _file;
        private readonly Dictionary<string, ContentControl> _content = new Dictionary<string, ContentControl>();

        public DockHost(DockingManager dock, IDockLayoutProfile profile, AppPaths paths)
        {
            _dock = dock; _profile = profile;
            _file = Path.Combine(paths.Config, "dock-" + Sanitize(profile.Name) + ".xml");   // 按机型，不按项目
        }

        public IReadOnlyList<DockPanelSpec> Panels => _profile.Panels;

        /// <summary>构建默认布局，再尝试恢复用户布局。</summary>
        public void Initialize()
        {
            _dock.Layout = Build();
            Restore();
        }

        public void Save()
        {
            try { new XmlLayoutSerializer(_dock).Serialize(_file); } catch (Exception) { }
        }

        /// <summary>重置：删除布局文件并立即按声明重建。</summary>
        public void Reset()
        {
            try { if (File.Exists(_file)) File.Delete(_file); } catch (Exception) { }
            _dock.Layout = Build();
        }

        /// <summary>显示某个面板（查看菜单用）。</summary>
        public void Show(string id)
        {
            var item = _dock.Layout.Descendents().OfType<LayoutContent>().FirstOrDefault(c => c.ContentId == id);
            if (item == null) return;
            var a = item as LayoutAnchorable;
            if (a != null) a.Show(); else item.IsActive = true;
        }

        // ───── 构建 ─────
        private LayoutRoot Build()
        {
            _content.Clear();
            var root = new LayoutRoot();
            var main = new LayoutPanel { Orientation = Orientation.Vertical };
            var mid = new LayoutPanel { Orientation = Orientation.Horizontal };
            var left = new LayoutAnchorablePane(); var right = new LayoutAnchorablePane();
            var bottom = new LayoutAnchorablePane(); var center = new LayoutDocumentPane();

            foreach (DockPanelSpec s in _profile.Panels.OrderBy(p => p.Order))
            {
                var content = new ContentControl();
                RegionManager.SetRegionName(content, s.Region);
                _content[s.Id] = content;

                if (s.Side == DockSide.Center)
                {
                    center.Children.Add(new LayoutDocument { Title = s.Title, ContentId = s.Id, CanClose = s.CanClose, Content = content });
                    continue;
                }
                var a = new LayoutAnchorable { Title = s.Title, ContentId = s.Id, CanClose = s.CanClose, CanHide = s.CanClose, Content = content };
                LayoutAnchorablePane pane = s.Side == DockSide.Left ? left : s.Side == DockSide.Right ? right : bottom;
                if (s.Size > 0)
                {
                    if (s.Side == DockSide.Bottom) pane.DockHeight = new GridLength(s.Size);
                    else pane.DockWidth = new GridLength(s.Size);
                }
                pane.Children.Add(a);
            }

            if (left.ChildrenCount > 0) mid.Children.Add(left);
            mid.Children.Add(center);
            if (right.ChildrenCount > 0) mid.Children.Add(right);
            main.Children.Add(mid);
            if (bottom.ChildrenCount > 0) main.Children.Add(bottom);
            root.RootPanel = main;
            return root;
        }

        // ───── 恢复 ─────
        private void Restore()
        {
            if (!File.Exists(_file)) return;
            try
            {
                var known = new HashSet<string>(_profile.Panels.Select(p => p.Id));
                var ser = new XmlLayoutSerializer(_dock);
                ser.LayoutSerializationCallback += (s, e) =>
                {
                    string id = e.Model.ContentId;
                    ContentControl c;
                    if (id == null || !known.Contains(id) || !_content.TryGetValue(id, out c)) { e.Cancel = true; return; }  // 已不存在的面板丢弃
                    e.Content = c;
                };
                ser.Deserialize(_file);
                EnsureAllPresent();
            }
            catch (Exception)
            {
                try { File.Delete(_file); } catch (Exception) { }    // 布局损坏：回到声明的默认布局
                _dock.Layout = Build();
            }
        }

        /// <summary>新增的面板不在旧布局文件里：恢复后补显示，避免"声明了却看不到"。</summary>
        private void EnsureAllPresent()
        {
            var present = new HashSet<string>(_dock.Layout.Descendents().OfType<LayoutContent>().Select(c => c.ContentId));
            if (_profile.Panels.All(p => present.Contains(p.Id))) return;
            // 有缺失：直接用声明布局重建（用户之前的调整会丢，但保证面板齐全）
            _dock.Layout = Build();
        }

        private static string Sanitize(string s)
        { return string.Concat((s ?? "Default").Where(c => Array.IndexOf(Path.GetInvalidFileNameChars(), c) < 0)); }
    }
}
