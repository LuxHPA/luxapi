# LuxApi

The types of the HTTP API and of the live hub of LuxDSP, the server of
[Lux High Precision Audio](https://luxhpa.github.io). LuxDSP, its admin interface and the LuxDroid app share them
through one JSON context.

To download, install and use Lux, see [luxhpa.github.io](https://luxhpa.github.io).

## Build

The library depends only on the .NET runtime; `luxdsp` and `luxdroid` reference it by relative
path, so it is cloned next to them. The build needs the .NET 10 SDK.

```sh
git clone https://github.com/LuxHPA/luxapi.git
dotnet build luxapi/LuxApi.slnx -c Release
dotnet test luxapi/LuxApi.slnx
```

## License

GPL-3.0-or-later, see [LICENSE](LICENSE).
