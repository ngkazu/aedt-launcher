namespace aedt_launcher
{
    internal enum FileKind
    {
        None,
        Error,
        Icepak,
        IcepakPackfile,
        Aedt,
        AedtArchive,
        SIwave,
        SIwaveArchive,
        ThreeDComp,
        EncryptedThreeDComp,
        LayoutComponent,
        EcadDatabase,
        Archive,
        Folder,
        File
    }

    internal sealed record DetectedFile(string FileName, FileKind FileType, string FileVersion, string FilePath, bool IsUnpacked, string? ErrorMessage = null)
    {
        public static DetectedFile None(string fileName) => new(fileName, FileKind.None, "None", "None", false);
    }
}
