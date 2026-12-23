namespace CoreBi.Engine.Infrastructure;

/// <summary>Local, bounded diagnostics. Never uploads logs or records API request headers.</summary>
public static class DiagnosticLog
{
    private static readonly object Sync = new();
    public static string Folder => Path.Combine(AppPaths.DataFolder, "Logs");

    // Messages from network/process responses can contain credentials. Keep type and call site only.
    public static void Write(string operation, Exception error) =>
        Append($"{DateTimeOffset.Now:O} {operation}: {error.GetType().FullName}\n{error.StackTrace}\n");

    /// <summary>Local measurement note written by the app itself (counts and names only, never external text).</summary>
    public static void Note(string operation, string message) =>
        Append($"{DateTimeOffset.Now:O} {operation}: {message}\n");

    private static void Append(string text)
    {
        try
        {
            lock (Sync)
            {
                Directory.CreateDirectory(Folder);
                string path = Path.Combine(Folder, "corebi.log");
                if (File.Exists(path) && new FileInfo(path).Length >= 1_048_576)
                    File.Move(path, path + ".previous", overwrite: true);
                File.AppendAllText(path, text);
            }
        }
        catch (Exception) { /* Logging must not replace the original failure. */ }
    }
}
