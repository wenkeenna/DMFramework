using Customer.X.Pack.Instruments;
using DM.InstrumentLib.Instruments.Keithley2400;
using Prism.Mvvm;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace Customer.X.Pack.ViewModels
{
    public sealed class SmuPanelViewModel : BindableBase
    {
        public Keithley2400ViewModel SmuA { get; }
        public Keithley2400ViewModel SmuB { get; }

        public SmuPanelViewModel(XInstruments inst)
        {
            // 把真实地址填进 VM，界面上显示的就是配置里的 COM 口
            SmuA = new Keithley2400ViewModel(inst.SmuA) { ResourceAddress = inst.SmuAAddress };
            SmuB = new Keithley2400ViewModel(inst.SmuB) { ResourceAddress = inst.SmuBAddress };
        }
    }
}
