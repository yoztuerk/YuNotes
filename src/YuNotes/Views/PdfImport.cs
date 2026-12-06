using System;
using System.IO;
using System.Threading.Tasks;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;

namespace YuNotes.Views;

/// <summary>
/// Brings a PDF from outside the notes folder (Downloads, the desktop…) into a YuNotes
/// folder, asking whether to move it or import a copy. A PDF opened where it lies on disk
/// never belongs to a folder and shows up as "No folder", so both Import PDF and opening a
/// PDF from File Explorer go through here.
/// </summary>
internal static class PdfImport
{
    /// <summary>True when <paramref name="path"/> is a PDF outside the notes folder.</summary>
    public static bool IsOutsideNotes(string path)
    {
        if (!path.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase)) return false;
        var root = App.Services.Settings.Current.DocumentsFolder.TrimEnd(Path.DirectorySeparatorChar)
                   + Path.DirectorySeparatorChar;
        return !Path.GetFullPath(path).StartsWith(root, StringComparison.OrdinalIgnoreCase);
    }

    /// <summary>
    /// Asks Move / Copy / Cancel and puts the PDF into <paramref name="folder"/>.
    /// Returns the imported file's path, or null when the user cancelled.
    /// </summary>
    public static async Task<string?> AskAndImportAsync(string path, string folder, XamlRoot root)
    {
        var notesRoot  = App.Services.Settings.Current.DocumentsFolder;
        var folderName = string.Equals(folder.TrimEnd(Path.DirectorySeparatorChar),
                                       notesRoot.TrimEnd(Path.DirectorySeparatorChar),
                                       StringComparison.OrdinalIgnoreCase)
            ? "YuNotes" : Path.GetFileName(folder);
        var ask = new ContentDialog
        {
            Title   = "Import PDF",
            Content = new TextBlock
            {
                TextWrapping = TextWrapping.Wrap,
                Text = $"Move \"{Path.GetFileName(path)}\" into {folderName}, or keep the original " +
                       $"where it is and import a copy?\n\nNotes you write go into the imported file only."
            },
            PrimaryButtonText   = "Move",
            SecondaryButtonText = "Copy",
            CloseButtonText     = "Cancel",
            DefaultButton       = ContentDialogButton.Primary,
            XamlRoot            = root
        };
        var choice = await ask.ShowAsync();
        if (choice == ContentDialogResult.None) return null;
        bool move = choice == ContentDialogResult.Primary;

        Directory.CreateDirectory(folder);
        var dest = UniquePath(folder, Path.GetFileNameWithoutExtension(path), ".pdf");
        if (move)
        {
            await Task.Run(() => File.Move(path, dest));
            Services.NoteTags.MovePath(path, dest);
            App.Services.Settings.Current.RecentDocuments.Remove(path);
            App.Services.Settings.Save();
        }
        else
        {
            await Task.Run(() => File.Copy(path, dest));
        }
        return dest;
    }

    private static string UniquePath(string folder, string title, string ext)
    {
        var safe = string.Join("_", title.Split(Path.GetInvalidFileNameChars()));
        var p    = Path.Combine(folder, safe + ext);
        int i    = 1;
        while (File.Exists(p)) p = Path.Combine(folder, $"{safe} ({i++}){ext}");
        return p;
    }
}
