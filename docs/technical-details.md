# Technical details

English | [日本語](./technical-details.ja.md)

This page describes how aedt-launcher detects files and ANSYS installations, and how it chooses the version to launch. For usage, see the [README](../README.md).

## File detection

| Type | Detection | Where the version comes from |
| --- | --- | --- |
| AEDT | `.aedt` extension | The line after `begin 'Desktop'` in the file body |
| AEDT Archive File | `.aedtz` extension (ZIP) | The same as AEDT, using the `$PROJECTDIR/*.aedt` entry inside the archive. Encrypted archives are not detected |
| SIwave Archive File | `.siwz` extension (ZIP) | The same as SIwave, using the first `.siw` entry inside the archive. Encrypted archives are not detected |
| SIwave | `.siw` extension | The line containing `DB_VERSION` |
| Icepak Packfile | `.tzr` / `.tgz` extension | The `model` entry inside the archive |
| Icepak | Folder containing `model` | The `model` file directly under the folder |

## Packing an Icepak folder

- **Solution ID**: `main` packs `model` and `problem`. Each `<id>.model` / `<id>.problem` pair in the folder is a separate solution. `ALL` packs `main` and every solution.
- The output is written to the parent folder as `<folder name>_<solution ID>.tzr`.
- Each Packfile contains `model` and `problem` (required), plus `job`, `image.ppm`, `materials_from_libraries`, `*.bool`, and `*.info` when they exist.

## Installation lookup

The launcher finds installed ANSYS versions from environment variables when it starts. Installations made after the launcher starts are not detected until it is restarted.

| Type | Environment variable | Executable |
|------|----------------------|------------|
| AEDT | `ANSYSEM_ROOT<xxx>` | `<value>\ansysedt.exe` |
| SIwave | `ANSYSEM_ROOT<xxx>` | `<value>\siwave.exe` |
| Icepak | `AWP_ROOT<xxx>` | `<value>\Icepak\bin\icepak<yy.r>win64.bat` |

- `<xxx>` is the last two digits of the year followed by the release number (2024.1 → `241`, 2025.2 → `252`).
- `<yy.r>` is the Icepak batch name version (2024.2 → `24.2`). The drop-down shows it as `2024.2`.
- Only installed versions are listed.

## Version choices

Choices by file type:

- AEDT files before 2024.1: installed 2024.x and older only.
- AEDT files from 2025.1: installed 2025.1 and later only.
- AEDT files from 2024.1 to 2024.2: all installed versions.
- Icepak: installed 2024.2 and older only.
- SIwave: all installed versions.

### Default selection

The default is the file's version if it is installed. If it is not installed:

- For a file of 2024.2 or older, the highest installed version up to 2024.2 is selected.
- Otherwise, the highest installed version is selected.

If the version cannot be read from the file, the drop-down and **Launch** are disabled. If no installed version matches, the drop-down is disabled and its tooltip explains why.
