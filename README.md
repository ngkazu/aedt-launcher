# aedt-launcher

English | [日本語](./README.ja.md)

A WPF launcher for ANSYS project files (Icepak / AEDT / SIwave). Drop a file or folder onto the window, or pass it as a command-line argument. The launcher detects the file type and version, then starts the matching ANSYS product.

## Purpose

When several ANSYS versions are installed, you must pick the right one for each file. This tool removes that step by:

- Detecting the file type and version automatically
- Launching the executable that matches the detected version
- Unpacking Icepak Packfiles (`.tzr` / `.tgz`) from the window
- Packing an Icepak project folder into `.tzr` Packfiles from the window

## Supported Files

| Type | Detection | Where the version comes from |
| --- | --- | --- |
| AEDT | `.aedt` extension | The line after `begin 'Desktop'` in the file body |
| AEDT Archive File | `.aedtz` extension (ZIP) | The same as AEDT, using the `$PROJECTDIR/*.aedt` entry inside the archive. Encrypted archives are not detected |
| SIwave Archive File | `.siwz` extension (ZIP) | The same as SIwave, using the first `.siw` entry inside the archive. Encrypted archives are not detected |
| SIwave | `.siw` extension | The line containing `DB_VERSION` |
| ICEPAK Packfile | `.tzr` / `.tgz` extension | The `model` entry inside the archive |
| ICEPAK | Folder containing `model` | The `model` file directly under the folder |

## Usage

1. Drag and drop a file or folder onto the window. You can also pass it as a command-line argument.
2. The file name, type, and version are displayed. When several files are dropped, all of them are listed in the File Name drop-down (full paths shown); select one to see its details.
3. Choose the version to launch in the drop-down next to the version. By default, the file's version is selected if it is installed.
4. Click **Launch** to start the selected version.
5. For an Icepak Packfile, click the **Unpack** button to unpack the archive into the folder that contains it.
6. For an Icepak folder, expand **Pack tzr** and click the pack button to create a Packfile (see below).

If the type cannot be detected, the type and version show `None`, and the buttons stay disabled.

The File Name drop-down also has a **Clear History...** entry at the bottom, which removes all files from the list.

### Pack tzr

For an Icepak folder (a folder containing `model`), the **Pack tzr** expander appears below the buttons.

- **Solution ID**: `main` packs `model` and `problem`. Each `<id>.model` / `<id>.problem` pair in the folder is a separate solution. `ALL` packs `main` and every solution.
- The output is written to the parent folder as `<folder name>_<solution ID>.tzr` (for example, `Box_main.tzr`). The output path is shown in the Pack tzr section.
- Each Packfile contains `model` and `problem` (required), plus `job`, `image.ppm`, `materials_from_libraries`, `*.bool`, and `*.info` when they exist.

### Settings

Click the gear icon in the status bar.

- **Theme**: System, Light, or Dark.
- **Check for updates**: checks the latest release on GitHub. The launcher also checks once at startup. When an update is available, a link appears in the status bar.
- **About**: shows version information (also opened with F1).

## Executable Configuration

The launcher finds installed ANSYS versions from environment variables when it starts. Installations made after the launcher starts are not detected until it is restarted.

| Type | Environment variable | Executable |
|------|----------------------|------------|
| AEDT | `ANSYSEM_ROOT<xxx>` | `<value>\ansysedt.exe` |
| SIwave | `ANSYSEM_ROOT<xxx>` | `<value>\siwave.exe` |
| Icepak | `AWP_ROOT<xxx>` | `<value>\Icepak\bin\icepak<yy.r>win64.bat` |

- `<xxx>` is the last two digits of the year followed by the release number (2024.1 → `241`, 2025.2 → `252`).
- `<yy.r>` is the Icepak batch name version (2024.2 → `24.2`). The drop-down shows it as `2024.2`.
- Only installed versions are listed.

Version choices by file type:

- AEDT files before 2024.1: installed 2024.x and older only (AEDT 2024.1 and earlier files cannot be opened in 2025.1 or later).
- AEDT files from 2025.1: installed 2025.1 and later only.
- AEDT files from 2024.1 to 2024.2: all installed versions.
- Icepak: installed 2024.2 and older only (Icepak ended at 2024.2).
- SIwave: all installed versions.

The default selection is the file's version if it is installed. If not, it is the highest installed version up to 2024.2 when the file is 2024.2 or older, or the highest installed version otherwise.

If the version cannot be read from the file, the drop-down is disabled and **Launch** stays disabled. If no installed version matches, the drop-down is disabled and the tooltip explains why.

## Build

- .NET 10 (`net10.0-windows`)
- Build with Visual Studio or `dotnet build`.

```powershell
dotnet build .\aedt-launcher\aedt-launcher.csproj -c Release
```

### Single-file publish

To distribute the launcher as a single executable with its dependencies embedded, use `dotnet publish`.

```powershell
dotnet publish .\aedt-launcher\aedt-launcher.csproj -c Release -r win-x64 --self-contained false `
  -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Platform=x64 -o .\publish
```

The output folder contains `aedt-launcher.exe`. Environment variables are read from the system, so no config file needs to be edited.

The target machine needs the .NET 10 Desktop Runtime. Add `--self-contained true` to bundle the runtime instead (larger output).

## Dependencies

- [SharpCompress](https://github.com/adamhathcock/sharpcompress) 0.50.12 (used to read and extract Tar / GZip archives)

## License

This project is licensed under the MIT License. See [LICENSE](./LICENSE) for details.
