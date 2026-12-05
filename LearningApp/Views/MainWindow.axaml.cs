using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Threading;
using LearningApp.ViewModels;

namespace LearningApp.Views;

public partial class MainWindow : Window
{
    private const double MinScale = 0.5;
    private const double MaxScale = 3.0;
    private const double Step = 0.1;

    private double _scale = 1.0;

    private readonly DispatcherTimer _toastTimer = new() { Interval = TimeSpan.FromSeconds(2.5) };
    private readonly DispatcherTimer _toastHideTimer = new() { Interval = TimeSpan.FromMilliseconds(200) };

    public MainWindow()
    {
        InitializeComponent();

        _toastTimer.Tick += (_, _) => HideToast();
        _toastHideTimer.Tick += (_, _) =>
        {
            _toastHideTimer.Stop();
            ZoomToast.IsVisible = false;
        };
        // Keep the toast up while the mouse is over it, so the reset button can be reached.
        ZoomToast.PointerEntered += (_, _) => _toastTimer.Stop();
        ZoomToast.PointerExited += (_, _) => _toastTimer.Start();

        // Tunnel so the zoom wins over ScrollViewers that would otherwise scroll on the wheel.
        AddHandler(PointerWheelChangedEvent, OnPointerWheel, RoutingStrategies.Tunnel, handledEventsToo: true);
        AddHandler(KeyDownEvent, OnKeyDownZoom, RoutingStrategies.Tunnel);
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        base.OnDataContextChanged(e);
        if (DataContext is MainWindowViewModel vm)
            ApplyScale(vm.Settings.UiScale, showToast: false);
    }

    private void OnZoomResetClick(object? sender, RoutedEventArgs e) => ApplyScale(1.0);

    private void ShowToast()
    {
        ZoomText.Text = $"{Math.Round(_scale * 100)} %";
        ZoomResetButton.IsEnabled = Math.Abs(_scale - 1.0) > 0.001;

        _toastHideTimer.Stop();
        ZoomToast.IsVisible = true;
        ZoomToast.Opacity = 1;

        _toastTimer.Stop();
        if (!ZoomToast.IsPointerOver)
            _toastTimer.Start();
    }

    private void HideToast()
    {
        _toastTimer.Stop();
        ZoomToast.Opacity = 0;
        _toastHideTimer.Start(); // collapse after the fade-out so it stops catching clicks
    }

    private void OnPointerWheel(object? sender, PointerWheelEventArgs e)
    {
        if ((e.KeyModifiers & KeyModifiers.Control) == 0 || e.Delta.Y == 0)
            return;

        ApplyScale(_scale + Math.Sign(e.Delta.Y) * Step);
        e.Handled = true;
    }

    private void OnKeyDownZoom(object? sender, KeyEventArgs e)
    {
        if ((e.KeyModifiers & KeyModifiers.Control) == 0)
            return;

        switch (e.Key)
        {
            case Key.OemPlus or Key.Add:
                ApplyScale(_scale + Step);
                break;
            case Key.OemMinus or Key.Subtract:
                ApplyScale(_scale - Step);
                break;
            case Key.D0 or Key.NumPad0:
                ApplyScale(1.0);
                break;
            default:
                return;
        }
        e.Handled = true;
    }

    private void ApplyScale(double scale, bool showToast = true)
    {
        _scale = Math.Round(Math.Clamp(scale, MinScale, MaxScale), 2);
        ZoomHost.LayoutTransform = new ScaleTransform(_scale, _scale);

        if (DataContext is MainWindowViewModel vm)
            vm.Settings.UiScale = _scale;

        if (showToast)
            ShowToast();
    }
}
