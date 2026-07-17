using System.Windows.Forms;

namespace DungeonTracker.Services;

/// <summary>
/// SaveFileDialog that works when the host process thread is MTA
/// (Dungeon Helper / embedded plugin UI). Common dialogs require STA/OLE.
/// </summary>
internal static class StaSaveFileDialog
{
    public static string? Show(
        string title,
        string filter,
        string fileName,
        string initialDirectory)
    {
        if (Thread.CurrentThread.GetApartmentState() == ApartmentState.STA)
            return ShowCore(title, filter, fileName, initialDirectory);

        string? result = null;
        Exception? error = null;
        var thread = new Thread(() =>
        {
            try
            {
                result = ShowCore(title, filter, fileName, initialDirectory);
            }
            catch (Exception ex)
            {
                error = ex;
            }
        });
        thread.SetApartmentState(ApartmentState.STA);
        thread.IsBackground = true;
        thread.Start();
        if (!thread.Join(TimeSpan.FromMinutes(5)))
            throw new TimeoutException("Save dialog timed out.");

        if (error != null)
            throw error;

        return result;
    }

    private static string? ShowCore(
        string title,
        string filter,
        string fileName,
        string initialDirectory)
    {
        using var dialog = new SaveFileDialog
        {
            Title = title,
            Filter = filter,
            FileName = fileName,
            InitialDirectory = initialDirectory,
            OverwritePrompt = true,
            AddExtension = true,
            CheckPathExists = true,
            RestoreDirectory = true
        };

        // Do not pass a cross-thread owner — the dialog runs on its own STA thread.
        if (dialog.ShowDialog() != DialogResult.OK || string.IsNullOrWhiteSpace(dialog.FileName))
            return null;

        return dialog.FileName;
    }
}
