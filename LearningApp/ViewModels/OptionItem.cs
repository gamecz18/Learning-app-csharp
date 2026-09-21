using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;

namespace LearningApp.ViewModels;

/// <summary>One selectable answer option shown in the quiz (possibly with a shuffled letter).</summary>
public partial class OptionItem : ObservableObject
{
    private static readonly SolidColorBrush BlueBrush = new(Color.Parse("#3D7BE0"));
    private static readonly SolidColorBrush PurpleBrush = new(Color.Parse("#8E5CD9"));
    private static readonly SolidColorBrush TealBrush = new(Color.Parse("#14A0A0"));
    private static readonly SolidColorBrush AmberBrush = new(Color.Parse("#E08A1E"));
    private static readonly SolidColorBrush GreenBrush = new(Color.Parse("#2E9E4F"));
    private static readonly SolidColorBrush WineBrush = new(Color.Parse("#96204A"));
    private static readonly SolidColorBrush RedBrush = new(Color.Parse("#D32F2F"));

    public OptionItem(string letter, string originalLetter, string text)
    {
        Letter = letter;
        OriginalLetter = originalLetter;
        Text = text;
    }

    /// <summary>Letter shown to the user (after shuffling).</summary>
    public string Letter { get; }

    /// <summary>Letter in the source file.</summary>
    public string OriginalLetter { get; }

    public string Text { get; }

    public string Display => $"{Letter}) {Text}";

    /// <summary>Colour of the round letter badge, so the options are easy to tell apart.</summary>
    public IBrush BadgeBrush => Letter switch
    {
        "A" => BlueBrush,
        "B" => PurpleBrush,
        "C" => TealBrush,
        "D" => AmberBrush,
        "E" => GreenBrush,
        "F" => WineBrush,
        "G" => RedBrush,
        _ => BlueBrush,
    };

    /// <summary>True when the question needs several options ticked (shown as a checkbox).</summary>
    [ObservableProperty] private bool _isMulti;

    [ObservableProperty] private bool _isSelected;
    [ObservableProperty] private bool _showCorrect;
    [ObservableProperty] private bool _showWrong;
    [ObservableProperty] private bool _isLocked;

    public void ResetState()
    {
        IsSelected = false;
        ShowCorrect = false;
        ShowWrong = false;
        IsLocked = false;
    }
}
