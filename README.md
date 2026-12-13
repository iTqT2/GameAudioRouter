<p align="center"><img src="assets/logo.png" width="128" alt="Game Audio Router logo"></p>

# Game Audio Router

A small Windows tray app that sends the audio of **newly installed Steam games** to the output device you choose (for example the **Game** channel of a GoXLR, Wave Link, Voicemeeter or any other mixer) — automatically, the first time the game is launched.

No more opening *Settings → Sound → Volume mixer* after every new game.

## How it works

1. You pick a target output device once (e.g. `Game (TC-Helicon GoXLR Mini)`).
2. The app runs in the tray and watches for programs that start playing sound.
3. When a program from a Steam library (`...\steamapps\common\<Game>\...`) plays sound and that game has **never been seen before**, its audio is routed to your target device.
4. The game is then remembered and **never touched again**. Windows itself keeps the per-app setting, so if you later move that game to another device by hand, the app will not fight you.

Details:

- **First launch = whole game.** During a game's first launch, every process from its folder that plays sound (launcher, game exe, crash reporter...) is routed, until the game closes.
- **Existing games are left alone.** On the very first start, every game already installed is marked as known, so routing you already set up is kept.
- **Manual choices are respected.** If a new game's exe already has an output chosen in Windows, the app leaves it as is.
- **Forget a game** in the settings window to have it routed again on its next launch.
- All Steam libraries on all drives are supported.

## Install

1. Download `GameAudioRouter.exe` from [Releases](../../releases).
2. Run it. The settings window opens; choose your target device and tick **Start with Windows**.
3. Close the window — the app keeps running in the tray. Double-click the tray icon to reopen settings.

Requires Windows 10 (2004 or later) or Windows 11.

## Build from source

Requires the [.NET 8 SDK](https://dotnet.microsoft.com/download).

```powershell
dotnet publish src/GameAudioRouter -c Release -r win-x64 --self-contained false -p:PublishSingleFile=true
```

## Notes

- Per-app routing uses the same undocumented Windows interface (`IAudioPolicyConfigFactory`) as the Volume Mixer's *App volume and device preferences* page. A future Windows update could change it.
- The app does not inject into or modify games; it only changes the Windows per-app audio setting. It should be safe with anti-cheat, but this is not guaranteed.
- Settings and a log are stored in `%APPDATA%\GameAudioRouter`.

## Contributing

Contributions are welcome: bug reports, ideas and pull requests.

1. Fork the repository and create a branch.
2. Make your change and check that `dotnet build src/GameAudioRouter` succeeds.
3. Open a pull request describing what changed and how you tested it.

Good first areas: other launchers (Epic, GOG, Xbox), more UI languages, and testing on different mixers.

## License

[MIT](LICENSE)
