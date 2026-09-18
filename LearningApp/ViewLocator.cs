using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using LearningApp.ViewModels;

namespace LearningApp;

/// <summary>
/// Maps a view model (LearningApp.ViewModels.XxxViewModel) to its view (LearningApp.Views.XxxView).
/// </summary>
[RequiresUnreferencedCode("Uses reflection to locate views.")]
public class ViewLocator : IDataTemplate
{
    public Control? Build(object? param)
    {
        if (param is null)
            return null;

        var name = param.GetType().FullName!.Replace("ViewModel", "View", StringComparison.Ordinal);
        var type = Type.GetType(name);

        if (type != null)
            return (Control)Activator.CreateInstance(type)!;

        return new TextBlock { Text = "View not found: " + name };
    }

    public bool Match(object? data) => data is ViewModelBase;
}
