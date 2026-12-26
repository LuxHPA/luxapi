# LuxApi

The types of the HTTP API and of the live hub of LuxDSP, the server of
[Lux High Precision Audio](https://luxhpa.github.io), and the client of that API.

| Project | Content |
|---|---|
| `LuxHPA.Api` | The types, with one JSON context |
| `LuxHPA.Api.Client` | The address of LuxDSP, the requests with their session and errors, the calls for the music, the lists read a page at a time and the retries of the live hub |
| `LuxHPA.Api.Live` | The connection to the live hub, the player it follows, the position in its track and its envelope |
| `LuxHPA.Api.Presentation` | What the interfaces show the same way: the formats, the signal path, the names of the sections, the causes and the failures, in English and Italian, the actions of the items, the information of an album, the sections, the orders, the filters, the letters and the discs of the library |

To download, install and use Lux, see [luxhpa.github.io](https://luxhpa.github.io).

## Build

The libraries depend only on the .NET runtime, `LuxHPA.Api.Client` also on the logging abstractions of .NET,
`LuxHPA.Api.Live` on the SignalR client and `LuxHPA.Api.Presentation` on the localization abstractions; `luxdsp`,
`luxdroid`, `luxos` and `luxcontroller` reference them by relative path, so this repository is cloned next to them. The
build needs the .NET 10 SDK.

```sh
git clone https://github.com/LuxHPA/luxapi.git
dotnet build luxapi/LuxApi.slnx -c Release
dotnet test luxapi/LuxApi.slnx
```

## License

GPL-3.0-or-later, see [LICENSE](LICENSE).
