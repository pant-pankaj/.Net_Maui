using OrbCatcher.Rendering;
using OrbCatcher.Services;

namespace OrbCatcher.Pages;

public partial class StartPage : ContentPage
{
    private readonly MenuDecorDrawable _decor = new();
    private IDispatcherTimer? _decorTimer;
    private bool _navigating;

    public StartPage()
    {
        InitializeComponent();
        Decor.Drawable = _decor;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        _navigating = false;

        var scores = GameServices.HighScores;
        BestLabel.Text = scores.Best.ToString();
        PlayedLabel.Text = scores.GamesPlayed.ToString();

        _decorTimer ??= CreateDecorTimer();
        _decorTimer.Start();

        // A gentle breathing title.
        TitleLabel.CancelAnimations();
        var pulse = new Animation
        {
            { 0, 0.5, new Animation(v => TitleLabel.Scale = v, 1, 1.06, Easing.SinInOut) },
            { 0.5, 1, new Animation(v => TitleLabel.Scale = v, 1.06, 1, Easing.SinInOut) },
        };
        pulse.Commit(TitleLabel, "pulse", length: 2400, repeat: () => true);
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        _decorTimer?.Stop();
        TitleLabel.AbortAnimation("pulse");
    }

    private IDispatcherTimer CreateDecorTimer()
    {
        var timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(33);
        timer.Tick += (_, _) => Decor.Invalidate();
        return timer;
    }

    private async void OnPlayClicked(object? sender, EventArgs e)
    {
        if (_navigating)
        {
            return;
        }

        _navigating = true;
        await PlayButton.ScaleToAsync(0.94, 60);
        await PlayButton.ScaleToAsync(1, 60);
        await Shell.Current.GoToAsync(AppShell.GameRoute);
    }

    private void OnHowToClicked(object? sender, EventArgs e)
    {
        HowToPanel.IsVisible = !HowToPanel.IsVisible;
        HowToButton.Text = HowToPanel.IsVisible ? "Hide rules" : "How to play";
    }
}
