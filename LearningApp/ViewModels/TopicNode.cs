using System.Collections.ObjectModel;
using System.ComponentModel;
using Avalonia.Media;
using CommunityToolkit.Mvvm.ComponentModel;
using LearningApp.Models;

namespace LearningApp.ViewModels;

/// <summary>
/// A node of the topic tree: either a folder (with children) or a single question file.
/// Folder check state is derived from its descendants (true / false / null = mixed).
/// </summary>
public sealed partial class TopicNode : ObservableObject
{
    private TopicNode(string name, TopicNode? parent, QuestionFile? file)
    {
        Name = name;
        Parent = parent;
        File = file;
        if (file is not null)
            file.PropertyChanged += OnFilePropertyChanged;
    }

    public string Name { get; }
    public TopicNode? Parent { get; }
    public QuestionFile? File { get; }
    public ObservableCollection<TopicNode> Children { get; } = new();

    public bool IsFolder => File is null;
    public bool IsFile => File is not null;
    public string Icon => IsFolder ? "📁" : "📄";

    public IBrush Accent => File?.Accent ?? Brushes.Transparent;

    [ObservableProperty]
    private bool _isExpanded = true;

    private IEnumerable<QuestionFile> AllFiles =>
        File is not null ? [File] : Children.SelectMany(c => c.AllFiles);

    public bool? IsChecked
    {
        get
        {
            if (File is not null) return File.IsSelected;
            var files = AllFiles.ToList();
            if (files.Count == 0 || files.All(f => !f.IsSelected)) return false;
            if (files.All(f => f.IsSelected)) return true;
            return null;
        }
        set
        {
            // A non-three-state CheckBox turns "mixed" into false on click; select everything instead.
            var target = value ?? true;
            if (IsFolder && value == false && IsChecked is null) target = true;
            foreach (var f in AllFiles) f.IsSelected = target;
        }
    }

    public string CountText
    {
        get
        {
            if (File is not null) return File.CountText;
            var files = AllFiles.ToList();
            var selected = files.Count(f => f.IsSelected);
            var questions = files.Sum(f => f.Questions.Count);
            return $"{selected}/{files.Count} témat · {questions} otázek";
        }
    }

    private void OnFilePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(QuestionFile.IsSelected)) return;
        for (var node = this; node is not null; node = node.Parent)
        {
            node.OnPropertyChanged(nameof(IsChecked));
            node.OnPropertyChanged(nameof(CountText));
        }
    }

    /// <summary>Unsubscribes this subtree from its files (the files outlive the tree).</summary>
    public void Detach()
    {
        if (File is not null) File.PropertyChanged -= OnFilePropertyChanged;
        foreach (var c in Children) c.Detach();
    }

    /// <summary>Builds a folder tree from the files' relative paths. Folders come before files.</summary>
    public static ObservableCollection<TopicNode> BuildTree(IEnumerable<QuestionFile> files)
    {
        var root = new TopicNode("", null, null);
        foreach (var file in files)
        {
            var parent = root;
            var parts = file.Group.Split(
                [Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar],
                StringSplitOptions.RemoveEmptyEntries);
            foreach (var part in parts)
            {
                var folder = parent.Children.FirstOrDefault(c =>
                    c.IsFolder && string.Equals(c.Name, part, StringComparison.OrdinalIgnoreCase));
                if (folder is null)
                {
                    folder = new TopicNode(part, parent, null);
                    parent.Children.Add(folder);
                }
                parent = folder;
            }
            parent.Children.Add(new TopicNode(file.Topic, parent, file));
        }
        Sort(root);
        // Top-level nodes keep the real root as parent so notifications still bubble harmlessly.
        return root.Children;
    }

    private static void Sort(TopicNode node)
    {
        var sorted = node.Children
            .OrderBy(c => c.IsFile)
            .ThenBy(c => c.Name, StringComparer.CurrentCultureIgnoreCase)
            .ToList();
        node.Children.Clear();
        foreach (var c in sorted)
        {
            node.Children.Add(c);
            Sort(c);
        }
    }
}
