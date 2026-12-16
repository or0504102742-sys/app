# Galaxy Buds Studio

Native Windows 11 desktop application for Samsung Galaxy Buds3 FE (SM-R420), built with WPF and .NET 8.

**The maintained desktop application lives in `src/`.** The root-level HTML interface and the older `galaxy-buds-ai-studio/` and `Buds3FE-Studio-Original/` folders are retained as legacy/reference material; they are not the primary WPF application.

## Start here

- Hebrew project guide: [README-HE.txt](README-HE.txt)
- Repository map and maintenance rules: [docs/REPOSITORY-STRUCTURE.md](docs/REPOSITORY-STRUCTURE.md)
- Current capabilities and limitations: [docs/STATUS-AND-LIMITS.md](docs/STATUS-AND-LIMITS.md)
- Protocol notes: [docs/Buds3FE-Protocol.md](docs/Buds3FE-Protocol.md)
- Quality and acceptance criteria: [docs/QUALITY-AND-ACCEPTANCE.md](docs/QUALITY-AND-ACCEPTANCE.md)
- Security and distribution: [docs/SECURITY-AND-DISTRIBUTION.md](docs/SECURITY-AND-DISTRIBUTION.md)

## Build and test

Open `src/GalaxyBudsStudio.csproj` with Visual Studio 2022 (including the .NET desktop development workload), or build from a Windows machine with .NET 8 SDK:

```powershell
dotnet restore src/GalaxyBudsStudio.csproj
dotnet test tests/GalaxyBudsStudio.Protocol.Tests/GalaxyBudsStudio.Protocol.Tests.csproj --configuration Release
dotnet build src/GalaxyBudsStudio.csproj --configuration Release
```

The GitHub Actions workflow **Build Integrated Galaxy Buds Studio + Buds Copilot** publishes the self-contained Windows x64 package, installer, protocol tests, and security scan. See the [Actions runs](https://github.com/or0504102742-sys/app/actions).

## Important hardware limitations

A successful build does not prove that every command is supported by the physical earbuds. Battery telemetry and hardware actions must only be reported as verified when supported by valid device data or acknowledgement/read-back. Features without hardware verification must remain clearly marked as unavailable or unverified. See [STATUS-AND-LIMITS](docs/STATUS-AND-LIMITS.md).

This is an independent community project and is not an official Samsung product.
