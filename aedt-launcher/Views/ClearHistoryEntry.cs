namespace aedt_launcher
{
    /// <summary>
    /// Sentinel item shown at the top of the history dropdown. Clicking it clears the history;
    /// keyboard navigation onto it is reverted by the window.
    /// </summary>
    internal sealed class ClearHistoryEntry
    {
        public override string ToString() => "Clear History...";
    }
}
