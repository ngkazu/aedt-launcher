# aedt-launcher Release History

---

English | [日本語](./RELEASE.ja.md)

A history of feature additions, fixes, and refactoring, organized by Git tag (release version), newest first.
PR/issue numbers were extracted from `gh pr list -R ngkazu/aedt-launcher --state merged` and `git log`.

## v0.3.4 (2027-01-01)

### Fixes
- Replaced the About window icon with a transparent-corner PNG and reduced the icon size embedded in the executable (#120).

### Refactoring / Other
- Split the `MainWindow` code-behind into partial class files (#115).
- Organized source files into folders (#116).
- Reduced duplication in `FileClass`, `FileDetector`, and the packager UI (#117).
- Applied minor cleanups (#118).
- Made the release workflow run tests and pinned GitHub Actions to commit SHAs.
- Documented the release procedure and issue language rules in the Copilot instructions.
- Removed the unsupported encrypted archive note from README.

## v0.3.3 (2026-12-26)

### Features
- Generalized archive detection, unpacking, and compression for File / Folder entries (ZIP, Tar variants, GZip, and more) (#104, #65, #106).
- Added a Release Notes window to the gear menu (#105).

### Fixes
- Fixed release notes link clicks and hand cursor, and reduced font sizes (#105).
- Detected Icepak Packfiles by the `.tzr` extension only.

### Refactoring / Other
- Added tests for spaces and non-ASCII names in compress / extract (#108).
- Updated README and the improvement memo, and documented the release procedure (#65, #104, #106).

## v0.3.2 (2026-12-23)

### Features
- Added detection of 3D Component (`.a3dcomp`) files (#85).
- Prevented multiple instances from running and forwarded dropped files to the running instance (#88).
- Detected `.aedbcomp` / ECAD Database (`.aedb`, `edb.def`) as the EDB version (#100, #77).

### Fixes
- Fixed `FileDetector` handling for issues #72 and #73 (#84).
- Fixed the history combo box losing its search input (#96).
- Properly handled unauthorized file access during detection and unpack (#102, #89).

### Refactoring / Other
- Consolidated history view refresh handling and fixed the search input issue (#97).
- Split history state and `ShowFile` out of `MainWindow` (#98).
- Cleaned up pack expander and theme menu lookup logic (#99, #93).
- Standardized the supported-file table in README.md to English (#101, #77).
- Removed completed items from the improvement memo and documented 3D Component support (#86, #87).

## v0.3.1 (2026-12-19)

### Fixes (Security)
- Fixed archive unpack exception handling and restricted update check URLs (#80).
- Prevented command and argument injection when launching files (#81).

### Refactoring / Other
- Moved `ReleaseVersion` out of `InstalledApps.cs` (#69).
- Moved `FileKind` and `DetectedFile` out of `FileClass.cs` (#70).
- Split test files by tested type and added optional tests (#71, #68).

## v0.3.0 (2026-12-14)

### Features
- Redesigned the GUI and added packing a `.tzr` from a Solution ID (#64).

## v0.2.5 (2026-12-12)

### Features
- Added an update check at startup and from the settings menu (#55).

## v0.2.4 (2026-12-11)

### Features
- Added an About dialog (#47, #46).
- Set the application icon and About image (#49).
- Added a standard title bar, status bar with theme menu, and theme-aware About dialog (#51, #50).

## v0.2.3 (2026-12-09)

### Features
- Showed launch success or failure in a status bar (#44).
- Allowed selecting among multiple dropped files (#45).

## v0.2.2 (2026-12-02)

### Features
- Detected executables via the `ANSYSEM_ROOT` / `AWP_ROOT` environment variables (#43, #9).

### Fixes
- Fixed the Quit item being cut off in the File menu (#42).

## v0.2.1 (2026-12-01)

### Features
- Added support for AEDTZ and SIwave archives (#39).

## v0.2.0 (2026-12-01)

### Features
- Added opening the project page from the About menu (#34).

### Refactoring / Other
- Replaced string-based file type detection with the `FileKind` enum (#33).
- Replaced SharpZipLib with SharpCompress for tar/gzip handling (#36).
- Updated README and memo for the SharpCompress change (#37).

## v0.1.2 (2026-11-22)

### Features
- Made Ctrl+Q quit the application.
- Excluded the executable itself from startup file analysis.
- Added a Release workflow that builds win-x64 artifacts on tag push.

### Fixes
- Fixed a crash on malformed files (#32).
- Fixed case-insensitive matching of model entries by name and extension (#31).
- Removed a hard-coded path separator in `CheckSAversion` (#29).
- Standardized naming conventions in the File menu (#28).
- Removed unused code, fixed naming typos, and disposed `Process` (#26).

### Refactoring / Other
- Separated extraction from launch and grouped detection results (#30).
- Removed unused csproj entries and the Settings file (#25).
- Added unit tests for version detection logic (#24).
- Cleaned up template values in `app.manifest` / `AssemblyInfo.cs` (#23).

## v0.1.1 (2026-11-19)

- Version number bump only (no functional changes).

## v0.1.0 (2026-11-19)

- Initial commit. Base implementation of the WPF-based AEDT file launcher (renamed IcepakClass to FileClass, updated SharpZipLib, added README/license, etc.).
- No associated PR (bulk commit from repository initialization).
