# Orb Catcher (.NET MAUI)

Orb Catcher is a small arcade game built with .NET MAUI and C#. Glowing orbs fall from a night sky and you slide a catcher along the bottom of the screen to collect them.

## How to play

- Drag anywhere on the screen to move the catcher left and right (on desktop, moving the mouse works too).
- **Gold orbs** are worth 1 point. If one falls past you, you lose a life.
- **Frost stars** are rare and fast, worth 5 points. Missing one costs nothing.
- **Red embers** are hazards. Catching one costs a life, so let them fall.
- Every 10 catches in a row raises your score multiplier (up to x5). A mistake resets the streak.
- Every 15 catches you go up a level: orbs fall faster, arrive more often, and more of them are embers.
- You start with 3 lives. Your best score and the number of rounds you've played are saved on the device.

The game has a start screen, the game board with score, level, streak and lives, a pause menu (the pause button, the Android back button, or leaving the app all pause the round), and a game over screen with your score, best score and longest streak.

## Project layout

| Folder | What it holds |
| --- | --- |
| `src/OrbCatcher.Core` | All game rules: falling orbs, catching, scoring, lives, levels and the high score store. Plain .NET, no UI. |
| `src/OrbCatcher.Game` | The MAUI screens (`StartPage`, `GamePage`), the `App` and `AppShell`, drawing code and styles. It also targets plain `net10.0`, so the screens can be compiled and checked on any OS. |
| `src/OrbCatcher` | The app itself: platform start-up code, app icon, splash screen and fonts. |
| `tests/OrbCatcher.Core.Tests` | xUnit tests for the game rules and the high score store. |

## Requirements

- .NET 10 SDK
- The MAUI workload: `dotnet workload install maui-android` (add `maui-ios` / `maui-maccatalyst` on a Mac, or `maui` on Windows)
- For Android: the Android SDK and a JDK (Visual Studio installs both; on the command line see https://aka.ms/dotnet-android-install-sdk)

## Run it

With Visual Studio 2022 (17.14 or later) or Visual Studio 2026: open `OrbCatcher.sln`, set **OrbCatcher** as the start-up project, pick an Android emulator or a phone, and press Run.

From the command line, with an emulator running or a phone connected:

```bash
dotnet build src/OrbCatcher/OrbCatcher.csproj -t:Run -f net10.0-android
```

Build an installable APK:

```bash
dotnet publish src/OrbCatcher/OrbCatcher.csproj -f net10.0-android -c Release -p:AndroidPackageFormat=apk -o artifacts/android
```

The signed APK ends up in `artifacts/android` (`*-Signed.apk`). Release builds are signed with the debug key by default, which is fine for testing on your own phone; use your own keystore before publishing to a store.

On a Mac the same project also builds for iOS and Mac Catalyst, and on Windows for Windows.

## Run the tests

```bash
dotnet test tests/OrbCatcher.Core.Tests/OrbCatcher.Core.Tests.csproj
```

## Continuous build

`.github/workflows/build.yml` runs on every push to `main` and every pull request. It runs the tests, compiles the screens, builds the Android APK and attaches it to the run as the **OrbCatcher-android** artifact, so you can download it from the run's page on GitHub and install it on a phone.
