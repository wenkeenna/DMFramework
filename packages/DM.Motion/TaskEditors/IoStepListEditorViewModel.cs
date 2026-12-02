using DM.Motion.Services;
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
    /// <summary>IO 步骤编辑对话框：编辑一份副本，确定时通过 DialogResult 回传列表。</summary>
    public sealed class IoStepListEditorViewModel : BindableBase, IDialogAware
    {
        private readonly IMotionService _motion;
        private IoStep _selected;

        public IoStepListEditorViewModel(IMotionService motion)
        {
            _motion = motion;
            OutputNames = motion.Outputs.Select(o => o.Name).ToList();
            InputNames = motion.Inputs.Select(i => i.Name).ToList();

            AddCommand = new DelegateCommand(() =>
            {
                var s = new IoStep { OutputKey = OutputNames.FirstOrDefault() ?? "" };
                Steps.Add(s);
                SelectedStep = s;
            });

            RemoveCommand = new DelegateCommand(() =>
            {
                var s = SelectedStep; if (s == null) return;
                int i = Steps.IndexOf(s);
                Steps.Remove(s);
                SelectedStep = Steps.Count == 0 ? null : Steps[Math.Min(i, Steps.Count - 1)];
            }, () => SelectedStep != null).ObservesProperty(() => SelectedStep);

            UpCommand = new DelegateCommand(() =>
            {
                int i = Steps.IndexOf(SelectedStep), j = i - 1;
                if (j < 0) return;
                var s = SelectedStep; Steps.Move(i, j); SelectedStep = s;
            }, () => SelectedStep != null && Steps.IndexOf(SelectedStep) > 0)
                .ObservesProperty(() => SelectedStep);

            DownCommand = new DelegateCommand(() =>
            {
                int i = Steps.IndexOf(SelectedStep), j = i + 1;
                if (j >= Steps.Count) return;
                var s = SelectedStep; Steps.Move(i, j); SelectedStep = s;
            }, () => SelectedStep != null && Steps.IndexOf(SelectedStep) < Steps.Count - 1)
                .ObservesProperty(() => SelectedStep);

            ConfirmCommand = new DelegateCommand(() =>
                RequestClose?.Invoke(new DialogResult(ButtonResult.OK,
                    new DialogParameters { { "Steps", Steps.ToList() } })));

            CancelCommand = new DelegateCommand(() =>
                RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel)));
        }

        public event Action<IDialogResult> RequestClose;

        public string Title { get; private set; } = "IO 动作";
        public IReadOnlyList<string> OutputNames { get; }
        public IReadOnlyList<string> InputNames { get; }

        public ObservableCollection<IoStep> Steps { get; private set; } = new ObservableCollection<IoStep>();

        public IoStep SelectedStep
        {
            get { return _selected; }
            set { SetProperty(ref _selected, value); }
        }

        public DelegateCommand AddCommand { get; }
        public DelegateCommand RemoveCommand { get; }
        public DelegateCommand UpCommand { get; }
        public DelegateCommand DownCommand { get; }
        public DelegateCommand ConfirmCommand { get; }
        public DelegateCommand CancelCommand { get; }

        // ───────── IDialogAware ─────────
        public bool CanCloseDialog() { return true; }
        public void OnDialogClosed() { }

        public void OnDialogOpened(IDialogParameters parameters)
        {
            Title = parameters.ContainsKey("Title") ? parameters.GetValue<string>("Title") : "IO 动作";

            IEnumerable<IoStep> src = parameters.ContainsKey("Steps")
                ? parameters.GetValue<IEnumerable<IoStep>>("Steps")
                : Enumerable.Empty<IoStep>();

            Steps = new ObservableCollection<IoStep>(
                (src ?? Enumerable.Empty<IoStep>()).Where(x => x != null).Select(x => x.Clone()));
            RaisePropertyChanged(nameof(Steps));

            SelectedStep = Steps.FirstOrDefault();
        }
    }
}
