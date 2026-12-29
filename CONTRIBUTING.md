# Contributing to aedt-launcher

This document is for developers who build, test, debug, or release aedt-launcher. For end-user documentation, see [README.md](./README.md).

## Requirements

- Windows (the app is a WPF application)
- .NET 10 SDK (`net10.0-windows`)
- Visual Studio with the .NET desktop development workload, or VS Code with the C# Dev Kit extension

## Repository Layout

| Path | Contents |
| --- | --- |
| `aedt-launcher/` | WPF application (`aedt-launcher.csproj`) |
| `aedt-launcher.Tests/` | xUnit tests and test data (`TestData/`) |
| `.github/` | Issue templates, Copilot instructions, and the release workflow |
| `memo/` | Improvement items and the issue workflow notes |
| `.vscode/` | VS Code debug configuration |

## Build

```powershell
dotnet build .\aedt-launcher\aedt-launcher.csproj -c Release
```

Build in both Debug and Release, and make sure the change does not add warnings.

### Single-file publish

The release workflow runs the same command. To produce a local build:

```powershell
dotnet publish .\aedt-launcher\aedt-launcher.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Platform=x64 -o .\publish
```

The output folder contains `aedt-launcher.exe`. Use `--self-contained true` to bundle the .NET runtime (larger output).

## Test

```powershell
dotnet test .\aedt-launcher.Tests\aedt-launcher.Tests.csproj
```

The tests use xUnit and cover file classification, version parsing, update checks, and Icepak packaging. Sample files in `aedt-launcher.Tests/TestData/` (AEDT, AEDT archive, SIwave, SIwave archive, and Icepak Packfile samples) are used by the tests. Add new samples there when a change depends on a file format.

## Run and Debug

- Press F5 in Visual Studio, or use **Run and Debug** in VS Code.
- The launcher finds ANSYS installations from environment variables at startup (see [Installation lookup](./docs/technical-details.md#installation-lookup)). To test version selection without a real installation, set `ANSYSEM_ROOT<xxx>` or `AWP_ROOT<xxx>` to a folder with a matching fake executable. Restart the launcher after changing these variables.

## Code Structure

All paths are relative to `aedt-launcher/`.

- `Models/`: `FileClass.cs` (file entry, unpack, and launch target selection), `DetectedFile.cs` (`FileKind` and `DetectedFile`), and `ReleaseVersion.cs`.
- `Detection/FileDetector.cs`: Detects the file type and version for each dropped path.
- `Packaging/`: `IcepakPackager.cs` creates Icepak `.tzr` Packfiles from a project folder, and `GenericCompressor.cs` compresses other files and folders.
- `Services/InstalledApps.cs`: Finds installed ANSYS products and their executables.
- `Services/AppLauncher.cs`: Validates the launch path and starts the ANSYS executable.
- `Services/ProjectLinks.cs`: Repository URL and the trusted URL prefix.
- `Services/UpdateChecker.cs`: Checks GitHub for newer releases.
- `Services/FileHistory.cs` / `Services/ReleaseNotes.cs`: Search history and release notes parsing.
- `Views/MainWindow.xaml` / `Views/MainWindow.xaml.cs`: Main UI and its event handling.
- `Views/MainWindow.History.cs` / `MainWindow.Packager.cs` / `MainWindow.Update.cs` / `MainWindow.Settings.cs`: `MainWindow` partial classes for search history, pack/compression, update check, and the settings menu.
- `Views/`: also `AboutWindow`, `ReleaseNotesWindow`, and `ClearHistoryEntry.cs`.

## Dependencies

- [SharpCompress](https://github.com/adamhathcock/sharpcompress) (used to read and extract Tar / GZip archives)

Add a package only when the existing code cannot do the job. Pin the version in the `.csproj`, as the current dependency is pinned.

## Versioning and Release

- Use semantic version tags in the form `vMAJOR.MINOR.PATCH`.
- Keep the tag in sync with `<Version>` in `aedt-launcher/aedt-launcher.csproj`.
- Create a tag only on a commit that includes the matching `<Version>` change.
- Pushing a `v*` tag runs [release.yml](./.github/workflows/release.yml). The workflow checks that the tag matches `<Version>`, publishes the win-x64 build, and attaches `aedt-launcher-<tag>.zip` to the GitHub Release. Do not attach the zip manually.

## Commits, Issues, and Pull Requests

- Write commit messages in English. Use a short summary line, followed by a body that explains the reason when needed.
- Use the templates in `.github/ISSUE_TEMPLATE/` for bug reports and feature requests.
- Items from `memo/improvement-items.md` should reference their item number in the issue.
- Close an issue with `Fixes #<number>` or `Closes #<number>` in a commit or pull request.
- The step-by-step workflow is described in [memo/github-workflow.md](./memo/github-workflow.md).

## License

This project is licensed under the MIT License. See [LICENSE](./LICENSE).
