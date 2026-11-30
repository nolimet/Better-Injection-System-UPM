# BetterInjectionSystem.Analyzers (source)

Unity cannot compile Roslyn analyzers itself, it only loads prebuilt DLLs. This folder holds the source of
`../Analyzers/BetterInjectionSystem.Analyzers.dll`. Unity ignores it because the folder name ends with `~`.

## Rebuilding the DLL

Requires the [.NET SDK](https://dot.net). From this folder run one of:

```
dotnet build
./build.ps1        # PowerShell
sh build.sh        # macOS / Linux
```

The DLL is copied to `../Analyzers/` automatically; return to Unity and it recompiles with the new analyzer.

## Notes

- The analyzer references `Microsoft.CodeAnalysis.CSharp` 4.3.0, the version Unity 6.x supports.
  A newer version makes older editors silently skip the analyzer.
- Keep the `.meta` file of the DLL: it carries the `RoslynAnalyzer` label that tells Unity to use it as an analyzer.
- `obj/` and `bin/` are build output and can be deleted.
