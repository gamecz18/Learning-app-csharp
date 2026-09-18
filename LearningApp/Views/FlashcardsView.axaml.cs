using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LearningApp.ViewModels;

namespace LearningApp.Views;

public partial class FlashcardsView : UserControl
{
    private TopLevel? _topLevel;

    public FlashcardsView()
    {
        InitializeComponent();
    }

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        _topLevel?.AddHandler(KeyDownEvent, OnKeyDown, RoutingStrategies.Tunnel);
        Dispatcher.UIThread.Post(() => Focus(), DispatcherPriority.Background);
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _topLevel?.RemoveHandler(KeyDownEvent, OnKeyDown);
        _topLevel = null;
        base.OnDetachedFromVisualTree(e);
    }

    private void OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (DataContext is not FlashcardsViewModel vm)
            return;

        switch (e.Key)
        {
            case Key.Enter:
            case Key.Space:
                vm.EnterPressed();
                e.Handled = true;
                break;
            case Key.D1:
            case Key.NumPad1:
                vm.UnknownCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.D2:
            case Key.NumPad2:
                vm.KnownCommand.Execute(null);
                e.Handled = true;
                break;
            case Key.Escape:
                vm.BackCommand.Execute(null);
                e.Handled = true;
                break;
        }
    }
}
