using System.Windows.Forms;

namespace DungeonTracker.Services;

/// <summary>
/// Clipboard access that works when the host process thread is MTA
/// (Dungeon Helper / embedded plugin UI).
/// </summary>
internal static class StaClipboard
{
    public static void SetText(string text)
    {
        if (string.IsNullOrEmpty(text))
            return;

        // Fast path when already on an STA thread (standalone WinForms).
        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
        {
            Clipboard.SetDataObject(text, copy: true, retryTimes: 10, retryDelay: 100);
            return;
        }

        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                Clipboard.SetDataObject(text, copy: true, retryTimes: 10, retryDelay: 100);
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        if (!thread.Join(TimeSpan.FromSeconds(5)))
            throw new TimeoutException("Clipboard copy timed out.");

        if (error != null)
            throw error;
    }
}
