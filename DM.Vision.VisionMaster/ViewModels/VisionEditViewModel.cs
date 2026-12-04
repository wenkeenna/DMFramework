using DM.Core.Vision;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading;
using System.Threading.Tasks;

namespace DM.Vision.VisionMaster.ViewModels
{
    public sealed class VisionEditViewModel : BindableBase, IDialogAware
    {
        private readonly IVisionSolution _vision;

        public VisionEditViewModel(IVisionSolution vision)
        {
            _vision = vision;

            SaveCommand = new DelegateCommand(async () => await SaveAsync());
            CloseCommand = new DelegateCommand(() =>
                RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel)));
        }

        public string Title => "视觉编辑";

        private string _status = "";
        public string Status
        {
            get => _status;
            private set => SetProperty(ref _status, value);
        }

        public DelegateCommand SaveCommand { get; }
        public DelegateCommand CloseCommand { get; }

        /// <summary>对话框关闭时通知 View 释放海康控件。</summary>
        public event Action CleanupRequested;

        public event Action<IDialogResult> RequestClose;

        private async Task SaveAsync()
        {
            try
            {
                await _vision.SaveAsync(CancellationToken.None);
                Status = "已保存";
            }
            catch (Exception ex)
            {
                Status = "保存失败：" + ex.Message;
            }
        }

        public bool CanCloseDialog() => true;

        public void OnDialogOpened(IDialogParameters parameters) { }

        public void OnDialogClosed()
        {
            CleanupRequested?.Invoke();
        }
    }
}
