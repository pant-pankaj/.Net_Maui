using OrbCatcher.Pages;

namespace OrbCatcher;

public partial class AppShell : Shell
{
    public const string GameRoute = "game";

    public AppShell()
    {
        InitializeComponent();
        Routing.RegisterRoute(GameRoute, typeof(GamePage));
    }
}
