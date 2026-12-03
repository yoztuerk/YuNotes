using System;
using System.IO;
using System.Text.Json;
using YuNotes.Models;

namespace YuNotes.Services;

public sealed class SettingsService
{
    private readonly string _path;
    public AppSettings Current { get; private set; } = new();

    public event Action? Changed;

    public SettingsService()
    {
        var dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "YuNotes");
        Directory.CreateDirectory(dir);
        _path = Path.Combine(dir, "settings.json");
    }

    public void Load()
    {
        try
        {
            if (File.Exists(_path))
            {
                var json = File.ReadAllText(_path);
                var loaded = JsonSerializer.Deserialize<AppSettings>(json);
                if (loaded is not null) Current = loaded;
            }
        }
        catch { /* keep defaults on corruption */ }

        if (string.IsNullOrEmpty(Current.DocumentsFolder))
        {
            Current.DocumentsFolder = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "YuNotes");
        }
        Save();
    }

    public string Snapshot() => JsonSerializer.Serialize(Current);

    // Puts back a Snapshot() by copying values into the existing Current object
    // (other parts of the app hold a reference to it), then saves.
    public void Restore(string snapshot)
    {
        var old = JsonSerializer.Deserialize<AppSettings>(snapshot);
        if (old is null) return;
        foreach (var p in typeof(AppSettings).GetProperties())
            if (p.CanRead && p.CanWrite) p.SetValue(Current, p.GetValue(old));
        Save();
    }

    // Moves `path` to the front of the recently opened notes (what Home's
    // "Continue where you left off" and the note list draw on). Paths compare
    // case-insensitively, as Windows does, so one note never lists twice.
    public void TouchRecent(string? path)
    {
        if (string.IsNullOrEmpty(path)) return;
        var recent = Current.RecentDocuments;
        if (recent.Count > 0 && string.Equals(recent[0], path, StringComparison.OrdinalIgnoreCase)) return;
        recent.RemoveAll(p => string.Equals(p, path, StringComparison.OrdinalIgnoreCase));
        recent.Insert(0, path);
        if (recent.Count > 30) recent.RemoveRange(30, recent.Count - 30);
        Save();
    }

    public void Save()
    {
        var json = JsonSerializer.Serialize(Current, new JsonSerializerOptions { WriteIndented = true });
        File.WriteAllText(_path, json);
        Changed?.Invoke();
    }
}
