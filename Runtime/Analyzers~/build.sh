#!/usr/bin/env sh
# Rebuilds the analyzer DLL Unity uses. Requires the .NET SDK (https://dot.net).
set -e
dotnet build "$(dirname "$0")/BetterInjectionSystem.Analyzers.csproj" -c Release
