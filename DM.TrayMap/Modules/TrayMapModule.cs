using DM.Engine.Hosting;
using DM.TrayMap.Services;
using DM.TrayMap.Tasks;
using DM.TrayMap.ViewModels;
using DM.TrayMap.Views;
using Prism.Ioc;
using Prism.Modularity;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Controls;

namespace DM.TrayMap.Modules
{
    /// <summary>托盘矩阵：服务注册 + 视图挂到 TrayRegion。</summary>
    public sealed class TrayMapModule : ModuleBase
    {
        protected override void Register(IContainerRegistry r)
        {
            // 服务
            r.RegisterSingleton<TrayGridService>();
            r.RegisterSingleton<ITrayGridService>(c => c.Resolve<TrayGridService>());

            // 单例：面板关掉再打开、或换布局后，托盘状态还在
            r.RegisterSingleton<TrayViewModel>();

            // 视图 + 自动装配 ViewModel
            r.RegisterForNavigation<TrayView, TrayViewModel>("TrayView");


            // ★ 托盘取点任务
            r.RegisterSingleton<GetTrayPointTaskType>();
            r.RegisterForNavigation<GetTrayPointEditorView, GetTrayPointEditorViewModel>("GetTrayPointEditorView");
        }

        protected override void Attach(ModuleScope s)
        {
            //ITrayProfile profile = null;
            //try { profile = s.Resolve<ITrayProfile>(); } catch (Exception) { }

            //if (profile != null && profile.Trays != null && profile.Trays.Count > 0)
            //    s.Resolve<TrayGridService>().LoadAll(profile.Trays);


            // 挂到布局里声明过的区域
            s.Resolve<IRegionManager>().RegisterViewWithRegion("TrayRegion", typeof(TrayView));

            s.TaskType<GetTrayPointTaskType>();
        }
    }
}
