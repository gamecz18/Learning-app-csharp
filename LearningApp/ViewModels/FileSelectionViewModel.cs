using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.Input;
using LearningApp.Models;

namespace LearningApp.ViewModels;

public partial class FileSelectionViewModel : ViewModelBase
{
    private readonly MainWindowViewModel _shell;

    public FileSelectionViewModel(MainWindowViewModel shell)
    {
        _shell = shell;
    }

    public ObservableCollection<QuestionFile> Files => _shell.Files;

    public bool HasFiles => Files.Count > 0;

    [RelayCommand]
    private void SelectAll()
    {
        foreach (var f in Files) f.IsSelected = true;
    }

    [RelayCommand]
    private void DeselectAll()
    {
        foreach (var f in Files) f.IsSelected = false;
    }

    [RelayCommand]
    private void Confirm()
    {
        if (!Files.Any(f => f.IsSelected))
        {
            // Never leave the app with nothing selected.
            foreach (var f in Files) f.IsSelected = true;
        }
        _shell.SaveSelection();
        _shell.ShowMenu();
    }
}
