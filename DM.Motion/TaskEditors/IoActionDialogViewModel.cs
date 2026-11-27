using DM.Motion.Tasks;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Motion.TaskEditors
{
    public sealed class IoActionDialogViewModel : BindableBase, IDialogAware
    {
        private string _title = "前后IO编辑", _status = "";
        private IoStep _selBefore, _selAfter;
        private ObservableCollection<IoStep> _before, _after;

        public IoActionDialogViewModel()
        {
            AddBeforeCommand = new DelegateCommand(() => Add(Before, s => SelectedBefore = s));
            RemoveBeforeCommand = new DelegateCommand(() => Remove(Before, SelectedBefore, s => SelectedBefore = s), () => SelectedBefore != null).ObservesProperty(() => SelectedBefore);
            AddAfterCommand = new DelegateCommand(() => Add(After, s => SelectedAfter = s));
            RemoveAfterCommand = new DelegateCommand(() => Remove(After, SelectedAfter, s => SelectedAfter = s), () => SelectedAfter != null).ObservesProperty(() => SelectedAfter);
            ConfirmCommand = new DelegateCommand(OnConfirm);
            CancelCommand = new DelegateCommand(() => RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel)));
        }

        public string Title { get { return _title; } private set { SetProperty(ref _title, value); } }
        public event Action<IDialogResult> RequestClose;
        public ObservableCollection<IoStep> Before { get { return _before; } private set { SetProperty(ref _before, value); } }
        public ObservableCollection<IoStep> After { get { return _after; } private set { SetProperty(ref _after, value); } }
        public IReadOnlyList<string> OutputOptions { get; private set; } = new string[0];
        public IReadOnlyList<string> InputOptions { get; private set; } = new string[0];
        public IoStep SelectedBefore { get { return _selBefore; } set { SetProperty(ref _selBefore, value); } }
        public IoStep SelectedAfter { get { return _selAfter; } set { SetProperty(ref _selAfter, value); } }
        public string Status { get { return _status; } set { SetProperty(ref _status, value); } }
        public bool ReadOnly { get; private set; }
        public bool CanEdit => !ReadOnly;
        public DelegateCommand AddBeforeCommand { get; }
        public DelegateCommand RemoveBeforeCommand { get; }
        public DelegateCommand AddAfterCommand { get; }
        public DelegateCommand RemoveAfterCommand { get; }
        public DelegateCommand ConfirmCommand { get; }
        public DelegateCommand CancelCommand { get; }

        public void OnDialogOpened(IDialogParameters p)
        {
            Title = p.ContainsKey("Title") ? p.GetValue<string>("Title") : "执行前/后 IO";
            ReadOnly = p.ContainsKey("ReadOnly") && p.GetValue<bool>("ReadOnly");
            OutputOptions = p.GetValue<IReadOnlyList<string>>("Outputs");
            InputOptions = p.GetValue<IReadOnlyList<string>>("Inputs");
            Before = Copy(p.GetValue<IEnumerable<IoStep>>("Before"));        // 副本：取消不影响原数据
            After = Copy(p.GetValue<IEnumerable<IoStep>>("After"));
            SelectedBefore = Before.FirstOrDefault(); SelectedAfter = After.FirstOrDefault();
            RaisePropertyChanged(nameof(OutputOptions)); RaisePropertyChanged(nameof(InputOptions)); RaisePropertyChanged(nameof(CanEdit));
        }

        private void Add(ObservableCollection<IoStep> list, Action<IoStep> select)
        { var s = new IoStep { OutputKey = OutputOptions.FirstOrDefault() ?? "" }; list.Add(s); select(s); }

        private void Remove(ObservableCollection<IoStep> list, IoStep s, Action<IoStep> select)
        { if (s == null) return; int i = list.IndexOf(s); list.Remove(s); select(list.Count == 0 ? null : list[Math.Min(i, list.Count - 1)]); }

        private void OnConfirm()
        {
            string e = IoStepRunner.Check(Before, "前置IO") ?? IoStepRunner.Check(After, "后置IO");
            if (e != null) { Status = e; return; }
            RequestClose?.Invoke(new DialogResult(ButtonResult.OK, new DialogParameters { { "Before", Before.ToList() }, { "After", After.ToList() } }));
        }

        private static ObservableCollection<IoStep> Copy(IEnumerable<IoStep> src)
        {
            var r = new ObservableCollection<IoStep>();
            foreach (var s in src ?? Enumerable.Empty<IoStep>())
                r.Add(new IoStep
                {
                    Enabled = s.Enabled,
                    OutputKey = s.OutputKey,
                    Value = s.Value,
                    DelayMs = s.DelayMs,
                    CheckInput = s.CheckInput,
                    InputKey = s.InputKey,
                    Expected = s.Expected,
                    TimeoutMs = s.TimeoutMs,
                    ContinueOnError = s.ContinueOnError,
                    Description = s.Description
                });
            return r;
        }

        public bool CanCloseDialog() { return true; }
        public void OnDialogClosed() { }
    }
}
