using CommunityToolkit.Mvvm.ComponentModel;

namespace LearningApp.ViewModels;

public abstract class ViewModelBase : ObservableObject
{
    /// <summary>Called by the shell when the page is being navigated away from.</summary>
    public virtual void OnLeaving() { }
}
