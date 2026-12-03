using DM.TrayMap.Models;
using Prism.Events;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.TrayMap.Events
{
    public sealed class TrayConfigChangedEvent : PubSubEvent<TrayConfig>
    {
    }
}
