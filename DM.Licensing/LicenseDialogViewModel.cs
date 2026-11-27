using DM.Core.Licensing;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Licensing
{
    public sealed class LicenseDialogViewModel : BindableBase, IDialogAware
    {
        private readonly ILicenseService _l; private string _msg = "";
        public LicenseDialogViewModel(ILicenseService l)
        {
            _l = l;
            ImportCommand = new DelegateCommand(() =>
            {
                var d = new Microsoft.Win32.OpenFileDialog { Filter = "授权文件|*.lic" };
                if (d.ShowDialog() != true) return;
                Message = _l.Import(d.FileName) ?? "导入成功。"; RaisePropertyChanged(string.Empty);
            });
            CopyCommand = new DelegateCommand(() => System.Windows.Clipboard.SetText(_l.MachineCode));
            CloseCommand = new DelegateCommand(() => RequestClose?.Invoke(new DialogResult(ButtonResult.OK)));
        }
        public string Title => "软件授权";
        public string MachineCode => _l.MachineCode;
        public string Status => _l.State == LicenseState.Valid ? "有效" : _l.State.ToString();
        public string Customer => _l.Customer;
        public string Expire => _l.ExpireDate?.ToString("yyyy-MM-dd") ?? "—";
        public int DaysLeft => _l.DaysLeft;
        public string Message { get { return _msg; } set { SetProperty(ref _msg, value); } }
        public string Detail => _l.Message;
        public DelegateCommand ImportCommand { get; }
        public DelegateCommand CopyCommand { get; }
        public DelegateCommand CloseCommand { get; }
        public event Action<IDialogResult> RequestClose;
        public bool CanCloseDialog() { return true; }
        public void OnDialogClosed() { }
        public void OnDialogOpened(IDialogParameters p) { }
    }
}
