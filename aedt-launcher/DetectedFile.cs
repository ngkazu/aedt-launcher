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
        EncryptedThreeDComp
    }

    internal sealed record DetectedFile(string FileName, FileKind FileType, string FileVersion, string FilePath, bool IsUnpacked)
    {
        public static DetectedFile None(string fileName) => new(fileName, FileKind.None, "None", "None", false);
    }
}
