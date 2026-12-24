using System.Diagnostics;
using OrbCatcher.Core;
using OrbCatcher.Rendering;
using OrbCatcher.Services;

namespace OrbCatcher.Pages;

public partial class GamePage : ContentPage
{
    private readonly GameEngine _engine = new();
    private readonly GameDrawable _drawable;
    private readonly Stopwatch _clock = new();
    private IDispatcherTimer? _timer;
    private double _lastTick;

    // Last values shown in the HUD, so labels only change when the game does.
    private int _shownScore = -1;
    private int _shownLives = -1;
    private int _shownLevel = -1;
    private int _shownCombo = -1;

    public GamePage()
    {
        InitializeComponent();

        _drawable = new GameDrawable(_engine);
        Board.Drawable = _drawable;

        _engine.LifeLost += OnLifeLost;
        _engine.LevelUp += OnLevelUp;
        _engine.GameOver += OnGameOver;
        _engine.OrbCaught += OnOrbCaught;
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        App.WentToBackground += OnWentToBackground;

        _timer ??= CreateTimer();
        _clock.Restart();
        _lastTick = 0;
        _timer.Start();

        if (_engine.HasSize && _engine.Phase == GamePhase.Ready)
        {
            StartRound();
        }
    }

    protected override void OnDisappearing()
    {
        base.OnDisappearing();
        App.WentToBackground -= OnWentToBackground;
        _timer?.Stop();
        _clock.Stop();

        if (_engine.Phase == GamePhase.Playing)
        {
            ShowPause();
        }
    }

    protected override bool OnBackButtonPressed()
    {
        switch (_engine.Phase)
        {
            case GamePhase.Playing:
                ShowPause();
                return true;
            case GamePhase.Paused:
                HidePause();
                return true;
            default:
                return base.OnBackButtonPressed();
        }
    }

    private IDispatcherTimer CreateTimer()
    {
        var timer = Dispatcher.CreateTimer();
        timer.Interval = TimeSpan.FromMilliseconds(16); // about 60 frames a second
        timer.Tick += OnTick;
        return timer;
    }

    private void OnTick(object? sender, EventArgs e)
    {
        var now = _clock.Elapsed.TotalSeconds;
        var delta = now - _lastTick;
        _lastTick = now;

        _engine.Update(delta);
        _drawable.Advance(delta);
        UpdateHud();
        Board.Invalidate();
    }

    private void OnBoardSizeChanged(object? sender, EventArgs e)
    {
        _engine.Resize((float)Board.Width, (float)Board.Height);

        if (_engine.HasSize && _engine.Phase == GamePhase.Ready)
        {
            StartRound();
        }
    }

    private void OnBoardTouched(object? sender, TouchEventArgs e)
    {
        if (e.Touches.Length > 0)
        {
            _engine.MoveCatcherTo(e.Touches[0].X);
        }
    }

    private void StartRound()
    {
        PauseOverlay.IsVisible = false;
        GameOverOverlay.IsVisible = false;
        PauseButton.IsVisible = true;
        _drawable.Reset();
        _engine.Start();
        UpdateHud(force: true);
        ShowBanner("Go!");
    }

    private void UpdateHud(bool force = false)
    {
        if (force || _engine.Score != _shownScore)
        {
            _shownScore = _engine.Score;
            ScoreLabel.Text = _shownScore.ToString();
        }

        if (force || _engine.Lives != _shownLives)
        {
            _shownLives = _engine.Lives;
            var lost = Math.Max(0, _engine.Config.StartingLives - _shownLives);
            LivesLabel.Text = new string('♥', _shownLives) + new string('♡', lost);
        }

        if (force || _engine.Level != _shownLevel)
        {
            _shownLevel = _engine.Level;
            LevelLabel.Text = $"Level {_shownLevel}";
        }

        if (force || _engine.Combo != _shownCombo)
        {
            _shownCombo = _engine.Combo;
            ComboLabel.Text = _shownCombo >= 3
                ? $"x{_engine.Multiplier} · {_shownCombo} in a row"
                : string.Empty;
        }
    }

    private void OnOrbCaught(object? sender, OrbCaughtEventArgs e)
    {
        if (e.Kind == OrbKind.Star)
        {
            ShowBanner($"+{e.Points}", 0.7);
        }
    }

    private void OnLifeLost(object? sender, LifeLostEventArgs e)
    {
        _drawable.Flash();
        GameServices.Buzz(strong: e.LivesLeft == 0);
        _ = ShakeAsync(LivesLabel);
    }

    private void OnLevelUp(object? sender, int level)
    {
        ShowBanner($"Level {level}");
        GameServices.Buzz();
    }

    private void OnGameOver(object? sender, EventArgs e)
    {
        var isNewBest = GameServices.HighScores.Submit(_engine.Score);

        FinalScoreLabel.Text = _engine.Score.ToString();
        NewBestLabel.IsVisible = isNewBest;
        SummaryLabel.Text =
            $"Best {GameServices.HighScores.Best} · Level {_engine.Level} · Longest streak {_engine.BestCombo}";

        PauseButton.IsVisible = false;
        GameOverOverlay.Opacity = 0;
        GameOverOverlay.IsVisible = true;
        _ = GameOverOverlay.FadeToAsync(1, 300);
    }

    private void OnWentToBackground(object? sender, EventArgs e)
    {
        if (_engine.Phase == GamePhase.Playing)
        {
            ShowPause();
        }
    }

    private void OnPauseClicked(object? sender, EventArgs e) => ShowPause();

    private void OnResumeClicked(object? sender, EventArgs e) => HidePause();

    private void OnRestartClicked(object? sender, EventArgs e) => StartRound();

    private async void OnMenuClicked(object? sender, EventArgs e)
    {
        // Leaving mid-round still counts the round, so nobody loses a good score.
        if (_engine.Phase is GamePhase.Playing or GamePhase.Paused && _engine.Score > 0)
        {
            GameServices.HighScores.Submit(_engine.Score);
        }

        _engine.Pause();
        await Shell.Current.GoToAsync("..");
    }

    private void ShowPause()
    {
        _engine.Pause();
        PauseScoreLabel.Text = $"Score {_engine.Score} · Level {_engine.Level}";
        PauseOverlay.IsVisible = true;
    }

    private void HidePause()
    {
        PauseOverlay.IsVisible = false;
        _lastTick = _clock.Elapsed.TotalSeconds; // don't count the paused time
        _engine.Resume();
    }

    private void ShowBanner(string text, double seconds = 1.1)
    {
        BannerLabel.Text = text;
        BannerLabel.AbortAnimation("banner");
        var length = (uint)(seconds * 1000);
        var animation = new Animation
        {
            { 0, 0.2, new Animation(v => BannerLabel.Opacity = v, 0, 1) },
            { 0, 0.2, new Animation(v => BannerLabel.Scale = v, 0.6, 1, Easing.CubicOut) },
            { 0.7, 1, new Animation(v => BannerLabel.Opacity = v, 1, 0) },
        };
        animation.Commit(BannerLabel, "banner", length: length);
    }

    private static async Task ShakeAsync(VisualElement element)
    {
        for (var i = 0; i < 3; i++)
        {
            await element.TranslateToAsync(-6, 0, 40);
            await element.TranslateToAsync(6, 0, 40);
        }

        await element.TranslateToAsync(0, 0, 40);
    }
}
