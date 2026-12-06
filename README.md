# Fuju.Material

[![Build and test](https://github.com/eimsound/Fuju.Material/actions/workflows/build.yml/badge.svg)](https://github.com/eimsound/Fuju.Material/actions/workflows/build.yml)

Fuju.Material is an opt-in Material 3 Expressive design system and control package for Fuju. It builds against Fuju's
public APIs; it has no dependency on Fuju.Fluent. Material design values and upstream attribution are in
[`src/Fuju.Material/Docs/MaterialTokens.md`](src/Fuju.Material/Docs/MaterialTokens.md) and
[`src/Fuju.Material/THIRD-PARTY-NOTICES.md`](src/Fuju.Material/THIRD-PARTY-NOTICES.md).

## Use the package

Reference `Fuju.Material` at a version available from your configured package source. Replace the example
`0.1.0-preview.1` with that version. The repository currently builds `0.1.0-preview.1` locally; that version is not a
claim of public NuGet availability. Install the design before creating the first window:

```xml
<PropertyGroup>
  <FujuFluent>false</FujuFluent>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="Fuju.Material" Version="0.1.0-preview.1" />
</ItemGroup>
```

```csharp
using Fuju.Material;

MaterialDesign.Install();
```

## Build and verify

The repository targets .NET 11. `global.json` configures `Fuju.Sdk` at `0.1.0-preview.11`; `Fuju` and `Fuju.Testing`
use that same version from `Directory.Build.props`. These are NuGet dependency coordinates, not a statement that the
packages are available on nuget.org or another feed. Restore uses the sources configured on your machine. Restore
dependencies, build the library, run its tests, or start the native gallery:

```sh
dotnet restore src/Fuju.Material/Fuju.Material.csproj
dotnet build src/Fuju.Material/Fuju.Material.csproj --no-restore
dotnet test tests/Fuju.Material.Tests/Fuju.Material.Tests.csproj
dotnet run --project samples/MaterialGallery/MaterialGallery.csproj
```

Build the local pre-release packages with `dotnet pack src/Fuju.Material/Fuju.Material.csproj -c Release` and
`dotnet pack src/Fuju.Icons.Material/Fuju.Icons.Material.csproj -c Release`. The gallery is a native
application built with `Fuju.Sdk`; its platform runtime packages and Native AOT toolchain are required to run it.

## Licence

The repository is distributed under the Apache License 2.0 in [`LICENSE`](LICENSE). Third-party source attribution and
licence details for the AndroidX Compose Material 3 tokens and Material Color Utilities algorithms are in
[`src/Fuju.Material/THIRD-PARTY-NOTICES.md`](src/Fuju.Material/THIRD-PARTY-NOTICES.md).
