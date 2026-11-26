using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Core.Data
{
    public interface IParameterPicker
    {
        /// <summary>弹出选择窗口，返回 "Root.Child"；取消返回 null。onlyNumeric：只列数值参数。</summary>
        string Pick(string current = null, bool onlyNumeric = false);
    }
}
