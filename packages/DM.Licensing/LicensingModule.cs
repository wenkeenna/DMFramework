using DM.Core.Licensing;
using DM.Engine.Hosting;
using Prism.Ioc;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Licensing
{
    public sealed class LicensingModule : ModuleBase
    {
        protected override void Register(IContainerRegistry r)
        {
            r.RegisterSingleton<LicenseService>();
            r.RegisterSingleton<ILicenseService>(c => c.Resolve<LicenseService>());
            // r.RegisterDialog<LicenseDialog, LicenseDialogViewModel>("LicenseDialog");
            r.RegisterDialog<LicenseDialogView, LicenseDialogViewModel>("LicenseDialog");
         
         
        }
        protected override void Attach(ModuleScope s)
        {
            var svc = s.Resolve<LicenseService>();
            var t = new System.Windows.Threading.DispatcherTimer { Interval = TimeSpan.FromMinutes(1) };
            t.Tick += (a, b) => svc.Refresh();            // 把 Load 改成 public Refresh()
            t.Start();
        }
    }
}
