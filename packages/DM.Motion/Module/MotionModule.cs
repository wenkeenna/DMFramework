using DM.Engine.Hosting;
using DM.Motion.Commands;
using DM.Motion.Models;
using DM.Motion.Sequence;
using DM.Motion.Services;
using DM.Motion.TaskEditors;
using DM.Motion.Tasks;
using DM.Scripting.Commands;
using Prism.Ioc;
using Prism.Modularity;
using Prism.Regions;
using System;
using System.Collections.Generic;
using System.Data.SqlClient;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace DM.Motion.Module
{
    [ModuleDependency("ScriptingModule")]
    public sealed class MotionModule : ModuleBase
    {
        protected override void Register(IContainerRegistry r)
        {
            r.RegisterSingleton<IMotionDriverCatalog, MotionDriverCatalog>();
            r.RegisterSingleton<MotionService>();


            r.RegisterSingleton<IMotionService>(c => c.Resolve<MotionService>());       // 与设备中心拿到同一实例
            r.RegisterSingleton<ManualMotionService>();

            r.RegisterSingleton<MoveAbsCommand>(); r.RegisterSingleton<MoveRelCommand>(); r.RegisterSingleton<HomeCommand>();
            r.RegisterSingleton<MoveMultiCommand>(); r.RegisterSingleton<Line2Command>();
            r.RegisterSingleton<SetOutCommand>(); r.RegisterSingleton<WaitInCommand>();

            r.RegisterSingleton<SingleAxisTaskType>(); r.RegisterSingleton<MultiAxisTaskType>();
            r.RegisterSingleton<Line2TaskType>(); r.RegisterSingleton<IoExecutionTaskType>();

            r.RegisterSingleton<MotionProfileProvider>(c => new MotionProfileProvider(() => c.Resolve<IMotionProfile>()));


            r.RegisterForNavigation<SingleAxisEditorView, SingleAxisEditorViewModel>("SingleAxisEditorView");
            r.RegisterForNavigation<MultiAxisEditorView, MultiAxisEditorViewModel>("MultiAxisEditorView");
            r.RegisterForNavigation<Line2EditorView, Line2EditorViewModel>("Line2EditorView");
            r.RegisterForNavigation<IoExecutionEditorView, IoExecutionEditorViewModel>("IoExecutionEditorView");


            if (!r.IsRegistered<Manual.IManualLayout>())          // 客户项目注册了自己的布局就不覆盖
                r.RegisterSingleton<Manual.IManualLayout, Manual.DefaultManualLayout>();

            r.RegisterSingleton<Manual.ViewModels.ManualMotionViewModel>();
            r.Register<Manual.Views.ManualMotionView>();

            r.RegisterSingleton<Manual.ViewModels.IOBoardMonitorViewModel>();
            r.Register<Manual.Views.IOBoardMonitorView>();

            if (r.IsRegistered<Sequence.ISequenceProfile>())
                r.RegisterSingleton<Sequence.ISequenceService, Sequence.SequenceService>();


            r.RegisterSingleton<EStopService>();
            if (r.IsRegistered<ISequenceProfile>())
            {
                r.RegisterSingleton<ISequenceService, SequenceService>();
                r.RegisterSingleton<MachineControlViewModel>();
                r.Register<MachineControlView>();
            }


            r.RegisterForNavigation<IoExecutionEditorView, IoExecutionEditorViewModel>("IoExecutionEditorView");

            // ★ 新增：前后 IO 编辑对话框（IoEditor.Edit 用的就是这个名字）
            r.RegisterDialog<IoActionDialogView, IoActionDialogViewModel>("IoActionDialog");


        }

        protected override void Attach(ModuleScope s)
        {
            s.Device<MotionService>()
             .TaskType<SingleAxisTaskType>().TaskType<MultiAxisTaskType>().TaskType<Line2TaskType>().TaskType<IoExecutionTaskType>()
             .Command<MoveAbsCommand>().Command<MoveRelCommand>().Command<HomeCommand>()
             .Command<MoveMultiCommand>().Command<Line2Command>().Command<SetOutCommand>().Command<WaitInCommand>();

            s.Resolve<IRegionManager>().RegisterViewWithRegion("ManualMotionRegion", typeof(Manual.Views.ManualMotionView));

            s.Resolve<IRegionManager>().RegisterViewWithRegion("IOBoardMonitorRegion", typeof(Manual.Views.IOBoardMonitorView));


            s.Resolve<IRegionManager>().RegisterViewWithRegion("MachineControlRegion", typeof(MachineControlView));

            // Attach
            //if (s.IsRegistered<ISequenceProfile>())   // 没声明流程的项目没有这个面板；若无此扩展，改成 try { s.Resolve<ISequenceService>() } catch
            //{
            //    s.Command<SeqCommand>();
            
            //}



        }
    }

    public static class MotionScopeExtensions
    {
        /// <summary>驱动模块用它登记自己：scope.MotionDriver("Leadshine", () => new LeadshineDriver())。</summary>
        public static ModuleScope MotionDriver(this ModuleScope s, string name, Func<IMotionDriver> factory)
        { s.Resolve<IMotionDriverCatalog>().Add(name, factory); return s; }
    }
}
