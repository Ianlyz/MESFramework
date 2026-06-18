using System.Collections.ObjectModel;
using System.Windows.Media;
using System.Windows.Threading;
using Prism.Mvvm;
using MESFramework.Core.Enums;
using MESFramework.Core.Interfaces;

namespace MESFramework.Module.TaskManagement.ViewModels;

public class TaskViewModel : BindableBase
{
    private readonly ITaskManager _taskManager;
    private readonly DispatcherTimer _refreshTimer;

    public ObservableCollection<TaskItemViewModel> Tasks { get; } = new();

    public TaskViewModel(ITaskManager taskManager)
    {
        _taskManager = taskManager;

        _refreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(500) };
        _refreshTimer.Tick += (s, e) => RefreshTasks();
        _refreshTimer.Start();

        RefreshTasks();
    }

    private void RefreshTasks()
    {
        var infos = _taskManager.GetAllTaskInfo();

        // 添加新任务或更新已有任务
        foreach (var info in infos)
        {
            var existing = Tasks.FirstOrDefault(t => t.TaskName == info.TaskName);
            if (existing != null)
            {
                existing.Update(info);
            }
            else
            {
                Tasks.Add(new TaskItemViewModel(info));
            }
        }
    }
}

public class TaskItemViewModel : BindableBase
{
    public string TaskName { get; }

    private TaskState _state;
    public TaskState State
    {
        get => _state;
        set
        {
            if (SetProperty(ref _state, value))
            {
                RaisePropertyChanged(nameof(StateText));
                RaisePropertyChanged(nameof(StateColor));
            }
        }
    }

    private string _currentStepName = "";
    public string CurrentStepName
    {
        get => _currentStepName;
        set => SetProperty(ref _currentStepName, value);
    }

    private int _currentStepIndex;
    private int _totalSteps;

    public string ProgressText => $"{_currentStepIndex + 1} / {_totalSteps}";

    public string StateText => _state switch
    {
        TaskState.Initializing => "初始化中",
        TaskState.Idle => "就绪",
        TaskState.Running => "运行中",
        TaskState.Paused => "已暂停",
        TaskState.Completed => "已完成",
        TaskState.InitializationFailed => "初始化失败",
        TaskState.Error => "错误",
        TaskState.Fatal => "致命错误",
        TaskState.Invalid => "已失效",
        _ => "未知"
    };

    public Brush StateColor => _state switch
    {
        TaskState.Initializing => new SolidColorBrush(Color.FromRgb(6, 182, 212)),
        TaskState.Idle => new SolidColorBrush(Color.FromRgb(37, 99, 235)),
        TaskState.Running => new SolidColorBrush(Color.FromRgb(34, 197, 94)),
        TaskState.Paused => new SolidColorBrush(Color.FromRgb(255, 167, 38)),
        TaskState.Completed => new SolidColorBrush(Color.FromRgb(244, 114, 182)),
        TaskState.InitializationFailed => new SolidColorBrush(Color.FromRgb(153, 27, 27)),
        TaskState.Error => new SolidColorBrush(Color.FromRgb(239, 83, 80)),
        TaskState.Fatal => new SolidColorBrush(Color.FromRgb(127, 29, 29)),
        TaskState.Invalid => new SolidColorBrush(Color.FromRgb(107, 114, 128)),
        _ => Brushes.Gray
    };

    public TaskItemViewModel(Core.Models.TaskInfo info)
    {
        TaskName = info.TaskName;
        Update(info);
    }

    public void Update(Core.Models.TaskInfo info)
    {
        State = info.State;
        _currentStepIndex = info.CurrentStepIndex;
        _totalSteps = info.TotalSteps;
        CurrentStepName = info.CurrentStepName;
        RaisePropertyChanged(nameof(ProgressText));
    }
}
