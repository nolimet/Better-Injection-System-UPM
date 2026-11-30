# Rebuilds the analyzer DLL Unity uses. Requires the .NET SDK (https://dot.net).
$ErrorActionPreference = 'Stop'
dotnet build "$PSScriptRoot/BetterInjectionSystem.Analyzers.csproj" -c Release
exit $LASTEXITCODE
