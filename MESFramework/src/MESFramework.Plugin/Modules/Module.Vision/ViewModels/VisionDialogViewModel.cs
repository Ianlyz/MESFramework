using Prism.Commands;
using Prism.Mvvm;
using Prism.Services.Dialogs;

namespace MESFramework.Module.Vision.ViewModels;

public class VisionDialogViewModel : BindableBase, IDialogAware
{
    public string Title => "Cognex 视觉配置";

    public DelegateCommand CloseCommand { get; }

    public event Action<IDialogResult>? RequestClose;

    public VisionDialogViewModel()
    {
        CloseCommand = new DelegateCommand(() => RequestClose?.Invoke(new DialogResult(ButtonResult.Cancel)));
    }

    public bool CanCloseDialog() => true;
    public void OnDialogClosed() { }
    public void OnDialogOpened(IDialogParameters parameters) { }
}
