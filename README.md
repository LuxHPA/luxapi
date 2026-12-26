# LuxApi

The types of the HTTP API and of the live hub of LuxDSP, the server of
[Lux High Precision Audio](https://luxhpa.github.io), and the client of that API.

| Project | Content |
|---|---|
| `LuxHPA.Api` | The types, with one JSON context |
| `LuxHPA.Api.Client` | The requests with their session and errors, the calls for the music and the retries of the live hub |
| `LuxHPA.Api.Live` | The connection to the live hub, the player it follows and the position in its track |

To download, install and use Lux, see [luxhpa.github.io](https://luxhpa.github.io).

## Build

The libraries depend only on the .NET runtime, and `LuxHPA.Api.Live` on the SignalR client; `luxdsp`, `luxdroid` and
`luxos` reference them by relative path, so this repository is cloned next to them. The build needs the .NET 10 SDK.

```sh
git clone https://github.com/LuxHPA/luxapi.git
dotnet build luxapi/LuxApi.slnx -c Release
dotnet test luxapi/LuxApi.slnx
```

## License

GPL-3.0-or-later, see [LICENSE](LICENSE).
