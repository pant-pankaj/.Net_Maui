namespace OrbCatcher;

public partial class App : Application
{
    public App()
    {
        InitializeComponent();

        // The game is designed for a night sky, so keep the dark look on every device.
        UserAppTheme = AppTheme.Dark;
    }

    /// <summary>Raised when the app goes to the background, so a running round can pause.</summary>
    public static event EventHandler? WentToBackground;

    protected override Window CreateWindow(IActivationState? activationState)
    {
        var window = new Window(new AppShell())
        {
            Title = "Orb Catcher",
        };

        window.Stopped += (_, _) => WentToBackground?.Invoke(this, EventArgs.Empty);
        window.Deactivated += (_, _) => WentToBackground?.Invoke(this, EventArgs.Empty);
        return window;
    }
}
