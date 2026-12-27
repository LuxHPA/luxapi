# LuxApi

The types and the .NET client for the HTTP API and live hub of LuxDSP, the server of [Lux High Precision
Audio](https://luxhpa.github.io).

| Project | Contents |
|---|---|
| `LuxHPA.Api` | The types, with one JSON context |
| `LuxHPA.Api.Client` | The LuxDSP address, requests with session and error handling, the music calls, paged lists and the live hub's retry policy |
| `LuxHPA.Api.Live` | The live hub connection, and the player it follows with its playback position and waveform envelope |
| `LuxHPA.Api.Presentation` | Presentation logic shared by the user interfaces, in English and Italian: formats, signal path, error messages, item actions, album information, and the library's sections, sort orders, filters, letter index and discs |

For downloads and the user guide, see [luxhpa.github.io](https://luxhpa.github.io).

## Build

The libraries depend on the .NET runtime. In addition, `LuxHPA.Api.Client` uses the .NET logging abstractions,
`LuxHPA.Api.Live` the SignalR client and `LuxHPA.Api.Presentation` the localization abstractions. `luxdsp`, `luxdroid`,
`luxos` and `luxcontroller` reference them by relative path, so clone this repository next to them. The build requires
the .NET 10 SDK.

```sh
git clone https://github.com/LuxHPA/luxapi.git
dotnet build luxapi/LuxApi.slnx -c Release
dotnet test luxapi/LuxApi.slnx
```

## License

GPL-3.0-or-later, see [LICENSE](LICENSE).
