# Fuju.Material

[![Build and test](https://github.com/eimsound/Fuju.Material/actions/workflows/build.yml/badge.svg)](https://github.com/eimsound/Fuju.Material/actions/workflows/build.yml)

Fuju.Material is an opt-in Material 3 Expressive design system and control package for Fuju. It builds against Fuju's
public APIs; it has no dependency on Fuju.Fluent. Material design values and upstream attribution are in
[`src/Fuju.Material/Docs/MaterialTokens.md`](src/Fuju.Material/Docs/MaterialTokens.md) and
[`src/Fuju.Material/THIRD-PARTY-NOTICES.md`](src/Fuju.Material/THIRD-PARTY-NOTICES.md).

## Use the package

The package is on [nuget.org](https://www.nuget.org/packages/Fuju.Material). Reference it, leave out the Fluent design,
and install the Material design before creating the first window:

```xml
<PropertyGroup>
  <FujuFluent>false</FujuFluent>
</PropertyGroup>
<ItemGroup>
  <PackageReference Include="Fuju.Material" Version="0.1.0-preview.*" />
</ItemGroup>
```

The examples here describe the source in this repository. Build from source for the controls added since the
published package.

```csharp
using Fuju.Material;

MaterialDesign.Install();
```

## Localisation

Built-in labels, input hints and accessible actions follow the language of the containing page. A calendar
uses the regional first day of the week. The time picker follows the user's clock preference. The
[package guide](src/Fuju.Material/README.md#localisation) shows how to override these choices. Try the
language and region controls on the gallery's Date picker page or change the clock on its Time picker page.

## Build and verify

The repository targets .NET 11. The version of Fuju's packages everything builds against is the version of `Fuju.Sdk` in
`global.json`. Restore dependencies, build the library, run its tests, or start the native gallery:

```sh
dotnet restore src/Fuju.Material/Fuju.Material.csproj
dotnet build src/Fuju.Material/Fuju.Material.csproj --no-restore
dotnet test --project tests/Fuju.Material.Tests
dotnet run --project samples/MaterialGallery/MaterialGallery.csproj
```

Build the local pre-release packages with `dotnet pack src/Fuju.Material/Fuju.Material.csproj -c Release` and
`dotnet pack src/Fuju.Icons.Material/Fuju.Icons.Material.csproj -c Release`. The gallery is a native
application built with `Fuju.Sdk`; its platform runtime packages and Native AOT toolchain are required to run it.

## Licence

The repository is distributed under the Apache License 2.0 in [`LICENSE`](LICENSE). Third-party source attribution and
licence details for the AndroidX Compose Material 3 tokens and Material Color Utilities algorithms are in
[`src/Fuju.Material/THIRD-PARTY-NOTICES.md`](src/Fuju.Material/THIRD-PARTY-NOTICES.md).
