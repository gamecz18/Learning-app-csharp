using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LearningApp.ViewModels;

namespace LearningApp.Views;

public partial class QuizView : UserControl
{
    private TopLevel? _topLevel;

    public QuizView()
    {
        InitializeComponent();
    }

    private QuizViewModel? Vm => DataContext as QuizViewModel;

    protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnAttachedToVisualTree(e);
        _topLevel = TopLevel.GetTopLevel(this);
        _topLevel?.AddHandler(KeyDownEvent, OnTopLevelKeyDown, RoutingStrategies.Tunnel);
        FocusInput();
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        _topLevel?.RemoveHandler(KeyDownEvent, OnTopLevelKeyDown);
        _topLevel = null;
        base.OnDetachedFromVisualTree(e);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (Vm is { } vm)
            vm.PropertyChanged += (_, args) =>
            {
                if (args.PropertyName is nameof(QuizViewModel.QuestionText) or nameof(QuizViewModel.IsOpen))
                    FocusInput();
            };
    }

    private void FocusInput()
    {
        Dispatcher.UIThread.Post(() =>
        {
            if (Vm is { IsOpen: true, CanEditAnswer: true })
                AnswerBox.Focus();
            else
                Focus();
        }, DispatcherPriority.Background);
    }

    private void OnOptionPressed(object? sender, PointerPressedEventArgs e)
    {
        if (sender is Border { DataContext: OptionItem item } && Vm is { } vm)
        {
            vm.SelectOptionCommand.Execute(item);
            e.Handled = true;
            Focus();
        }
    }

    private void OnTopLevelKeyDown(object? sender, KeyEventArgs e)
    {
        if (Vm is not { } vm)
            return;

        var inTextBox = e.Source is TextBox;

        switch (e.Key)
        {
            case Key.Enter:
                vm.EnterPressed();
                e.Handled = true;
                return;
            case Key.Escape:
                vm.PauseCommand.Execute(null);
                e.Handled = true;
                return;
            case Key.Left when !inTextBox:
                if (vm.CanGoBack) vm.PreviousCommand.Execute(null);
                e.Handled = true;
                return;
            case Key.Right when !inTextBox:
                if (vm.CanGoNext) vm.NextCommand.Execute(null);
                e.Handled = true;
                return;
        }

        if (inTextBox || vm.IsOpen)
            return;

        var ch = e.Key switch
        {
            >= Key.A and <= Key.H => (char)('A' + (e.Key - Key.A)),
            >= Key.D1 and <= Key.D8 => (char)('1' + (e.Key - Key.D1)),
            >= Key.NumPad1 and <= Key.NumPad8 => (char)('1' + (e.Key - Key.NumPad1)),
            _ => '\0',
        };
        if (ch != '\0')
        {
            vm.SelectByKey(ch);
            e.Handled = true;
        }
    }
}
