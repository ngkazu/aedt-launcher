# aedt-launcher

English | [日本語](./README.ja.md)

aedt-launcher is a Windows launcher for ANSYS project files (Icepak / AEDT / SIwave). Drop a file or folder onto the window, or pass it as a command-line argument. The launcher detects the file type and version, then starts the matching ANSYS product.

## Features

- Detects the file type and version automatically
- Launches the ANSYS version that matches the file
- Unpacks Icepak Packfiles and other recognized archives (ZIP, Tar variants, RAR, ACE, ARC, ARJ, LZW, ...)
- Packs an Icepak project folder into `.tzr` Packfiles
- Compresses any other file or folder into a ZIP or Tar archive
- Light and dark themes
- Checks GitHub for new releases
- Shows release notes in the app

## Requirements

- Windows
- [.NET 10 Desktop Runtime](https://dotnet.microsoft.com/download/dotnet/10.0)
- One or more ANSYS installations (AEDT, SIwave, or Icepak)

## Installation

1. Download `aedt-launcher-<version>.zip` from the [Releases](https://github.com/ngkazu/aedt-launcher/releases) page.
2. Extract the zip to any folder.
3. Run `aedt-launcher.exe`.

## Usage

1. Drag and drop a file or folder onto the window. You can also pass it as a command-line argument.
2. The file name, type, and version are displayed. When several files are dropped, all of them are listed in the File Name drop-down. Select one to see its details.
3. Choose the version to launch in the drop-down next to the version. By default, the file's version is selected if it is installed.
4. Click **Launch** to start the selected version.

If the type or version cannot be detected, both show `None`, and the buttons stay disabled.

### Supported files

| Type | Extension |
| --- | --- |
| AEDT | `.aedt`, `.aedtz` |
| SIwave | `.siw`, `.siwz` |
| Icepak Packfile | `.tzr` |
| Icepak folder | A folder that contains `model` |
| 3D Component | `.a3dcomp` |
| Layout Component | `.aedbcomp` |
| ECAD Database | `.aedb` folder, or `edb.def` |
| Archive | Any other file recognized as a ZIP, Tar (plain or wrapped in GZip/BZip2/LZip/XZ), GZip, RAR, ACE, ARC, ARJ, or LZW archive |
| Folder | Any other folder |
| File | Any other file |

Encrypted `.aedtz` and `.siwz` archives cannot be detected.

3D Component, Layout Component, and ECAD Database files are shown with their type and version (EDB version for the last two), but cannot be launched. Archive, Folder, and File entries are shown with their type only and cannot be launched.

### Unpacking an archive

For an Icepak Packfile or any other recognized archive, click **Unpack** to extract its contents into the folder that contains it. Existing files and folders with the same name are overwritten.

### Packing an Icepak folder

For an Icepak folder, expand **Pack tzr** below the buttons.

- **Solution ID**: `main` packs `model` and `problem`. `ALL` packs `main` and every solution in the folder.
- The output is written to the parent folder as `<folder name>_<solution ID>.tzr` (for example, `Box_main.tzr`).

### Compressing a file or folder

For a Folder or File entry, expand **Compression** below the buttons.

- **Compression Format**: choose the archive format to create (ZIP, Tar Only, Tar + GZip, Tar + BZip2, Tar + LZip; GZip Only is also offered for a single file).
- The output is written next to the source as `<name><default extension for the format>` (for example, `Box.zip` or `data.txt.gz`).

### Settings

Click the gear icon in the status bar.

- **Theme**: System, Light, or Dark.
- **Check for updates**: Checks the latest release on GitHub. The launcher also checks once at startup. When an update is available, a link appears in the status bar.
- **Release Notes...**: Shows the release notes. Links in the window switch between the English and Japanese versions.
- **About**: Shows version information. You can also press F1.

### Clearing the history

Click **Clear History...** at the bottom of the File Name drop-down to remove all files from the list.

## Troubleshooting

**The type or version shows `None`.**
The file may not be a supported type, or its version cannot be read. Encrypted archives are not supported.

**The version drop-down or Launch button is disabled.**
The version cannot be read from the file, or no installed version matches. Hover over the drop-down to see the reason.

**A newly installed ANSYS version does not appear.**
The launcher reads installed versions at startup. Restart the launcher.

**Which versions can I choose?**
The choices depend on the file type and version. See [Version choices](https://github.com/ngkazu/aedt-launcher/blob/main/docs/technical-details.md#version-choices).

## More information

- [Technical details](https://github.com/ngkazu/aedt-launcher/blob/main/docs/technical-details.md): detection rules, installation lookup, and version selection
- [CONTRIBUTING.md](https://github.com/ngkazu/aedt-launcher/blob/main/CONTRIBUTING.md): building, testing, and releasing
- [Release notes](https://github.com/ngkazu/aedt-launcher/blob/main/RELEASE.md): what's new in each version

## Dependencies

- [SharpCompress](https://github.com/adamhathcock/sharpcompress) 0.50.12 (used to read/extract ZIP, Tar variants, GZip, RAR, ACE, ARC, ARJ, and LZW archives, and to write ZIP, Tar variants, and GZip archives)

## License

This project is licensed under the MIT License. See [LICENSE](./LICENSE) for details.
