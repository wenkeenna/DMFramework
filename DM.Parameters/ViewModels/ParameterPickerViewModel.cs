using DM.Core.Data;
using DM.Parameters.Models;
using DM.Parameters.Services;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Parameters.ViewModels
{
    public sealed class ParameterPickerViewModel : BindableBase, IDialogAware
    {
        private readonly IDataContainer _data;
        private string _filter = "", _status = "";
        private ParamNode _selected;

        public ParameterPickerViewModel(IDataContainer data)
        {
            _data = data;
            ChooseCommand = new DelegateCommand(Choose, () => _selected is ParamLeafNode).ObservesProperty(() => Selected);
            CancelCommand = new DelegateCommand(() => RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel)));
        }

        public string Title => "选择参数";
        public event Action<IDialogResult> RequestClose;
        public ObservableCollection<ParamGroupNode> Groups { get; } = new ObservableCollection<ParamGroupNode>();
        public ParamNode Selected { get { return _selected; } set { SetProperty(ref _selected, value); } }
        public string Status { get { return _status; } set { SetProperty(ref _status, value); } }
        public string Filter { get { return _filter; } set { if (SetProperty(ref _filter, value ?? "")) ParameterTree.ApplyFilter(Groups, _filter); } }
        public DelegateCommand ChooseCommand { get; }
        public DelegateCommand CancelCommand { get; }

        public void Choose()
        {
            var leaf = _selected as ParamLeafNode;
            if (leaf == null) return;
            RequestClose?.Invoke(new DialogResult(ButtonResult.OK, new DialogParameters { { "Key", leaf.Key } }));
        }

        public bool CanCloseDialog() { return true; }
        public void OnDialogClosed() { }

        public void OnDialogOpened(IDialogParameters p)
        {
            bool numeric = p.ContainsKey("Numeric") && p.GetValue<bool>("Numeric");
            string current = p.ContainsKey("Current") ? p.GetValue<string>("Current") : null;

            // 项目、设备、运行时三个作用域合并显示（运行时的是脚本写入的结果，也可以被后续命令引用）
            var all = _data.Snapshot(DataScope.Project).Concat(_data.Snapshot(DataScope.Machine)).Concat(_data.Snapshot(DataScope.Runtime));
            if (numeric) all = all.Where(kv => kv.Value is double || kv.Value is long || kv.Value is int || kv.Value is float);

            foreach (var g in ParameterTree.Build(all, DataScope.Project, null)) Groups.Add(g);
            Status = Groups.Count == 0 ? "没有可选的参数。" : "双击参数即可选中。";

            if (!string.IsNullOrWhiteSpace(current))
            {
                var leaf = ParameterTree.FindLeaf(Groups, current.Trim());
                if (leaf != null) { var g = ParameterTree.FindGroup(Groups, leaf.Root); if (g != null) g.IsExpanded = true; leaf.IsSelected = true; }
            }
        }
    }
}
