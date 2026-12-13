namespace SongPrismVR.Core;

// Installation-local preference, intentionally separate from imported/exported VR presets.
public static class LogStorage
{
    private static readonly object Sync = new();
    private const string PolicyFile = "logging-policy-v2.txt";
    private const string EnabledFile = "logging-enabled.txt";

    public static string LogDirectory(string gameRoot) => SafePath(gameRoot, "logs");
    private static string Config(string root) => SafePath(root, "config");

    private static string SafePath(string root, string child)
    {
        string path = Path.GetFullPath(Path.Combine(root, "vrmod", child));
        CheckParents(path);
        return path;
    }

    private static void CheckParents(string path)
    {
        for (DirectoryInfo? d = new(path); d is not null; d = d.Parent)
            if (d.Exists && (d.Attributes & FileAttributes.ReparsePoint) != 0)
                throw new IOException("Log management does not follow directory links.");
    }

    private static void CheckFile(string path)
    {
        if (File.Exists(path) && (File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Log management does not follow file links.");
    }

    public static bool IsEnabled(string root)
    {
        try
        {
            string config = Config(root);
            string marker = Path.Combine(config, PolicyFile);
            string enabled = Path.Combine(config, EnabledFile);
            CheckFile(marker); CheckFile(enabled);
            return File.Exists(marker) && File.ReadAllText(marker).Trim() == "complete" &&
                File.Exists(enabled) && File.ReadAllText(enabled).Trim() == "on";
        }
        catch { return false; }
    }

    // Missing marker means an older installation, whose logging was unconditional.
    // Pending cleanup retries without resetting a subsequent user preference.
    public static LogCleanupResult Initialize(string root, bool installed = false)
    {
        lock (Sync)
        {
            string config = Config(root);
            Directory.CreateDirectory(config);
            string marker = Path.Combine(config, PolicyFile);
            CheckFile(marker);
            if (File.Exists(marker) && File.ReadAllText(marker).Trim() == "complete") return new();
            if (!File.Exists(marker) || File.ReadAllText(marker).Trim() != "pending")
            {
                WriteAtomic(Path.Combine(config, EnabledFile), "off");
                WriteAtomic(marker, "pending");
            }
            LogCleanupResult result = Clear(root);
            // Only the installed runtime/settings app may touch this user's legacy updater log.
            if (installed)
            {
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                if (!string.IsNullOrEmpty(local))
                {
                    string dir = Path.Combine(local, "SongPrismVR");
                    string old = Path.Combine(dir, "update.log");
                    if (File.Exists(old))
                    {
                        CheckParents(dir);
                        CheckFile(old);
                        File.Delete(old);
                        result.Deleted++;
                    }
                }
            }
            if (result.Failed == 0) WriteAtomic(marker, "complete");
            return result;
        }
    }

    public static void SetEnabled(string root, bool enabled)
    {
        lock (Sync)
        {
            LogCleanupResult result = Initialize(root);
            if (result.Failed != 0) throw new IOException("Close the game and retry log cleanup.");
            WriteAtomic(Path.Combine(Config(root), EnabledFile), enabled ? "on" : "off");
        }
    }

    private static void WriteAtomic(string path, string value)
    {
        CheckFile(path);
        string temp = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try
        {
            using (var output = new StreamWriter(new FileStream(temp, FileMode.CreateNew, FileAccess.Write, FileShare.None)))
                output.Write(value);
            if (File.Exists(path)) File.Replace(temp, path, null);
            else File.Move(temp, path);
        }
        finally { if (File.Exists(temp)) File.Delete(temp); }
    }

    public static void AppendUpdate(string root, string message)
    {
        try
        {
            if (!IsEnabled(root)) return;
            string directory = LogDirectory(root);
            Directory.CreateDirectory(directory);
            string path = Path.Combine(directory, "update.log");
            CheckFile(path);
            File.AppendAllText(path, $"[{DateTimeOffset.Now:O}] {message}{Environment.NewLine}");
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    public static IReadOnlyList<string> Files(string root)
    {
        string directory = LogDirectory(root);
        if (!Directory.Exists(directory)) return Array.Empty<string>();
        return Directory.GetFiles(directory, "*", SearchOption.TopDirectoryOnly)
            .Where(path => Path.GetFileName(path).Equals("update.log", StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileName(path).Equals("runtime-bootstrap.jsonl", StringComparison.OrdinalIgnoreCase) ||
                Path.GetFileName(path).Equals("scene-list.jsonl", StringComparison.OrdinalIgnoreCase))
            .Where(path => (File.GetAttributes(path) & FileAttributes.ReparsePoint) == 0).ToArray();
    }

    public static LogCleanupResult Clear(string root)
    {
        lock (Sync)
        {
            LogCleanupResult result = new();
            foreach (string path in Files(root))
            {
                try
                {
                    CheckFile(path);
                    long length = new FileInfo(path).Length;
                    File.Delete(path);
                    result.Deleted++; result.Bytes += length;
                }
                catch (IOException) { result.Failed++; }
                catch (UnauthorizedAccessException) { result.Failed++; }
            }
            return result;
        }
    }
}

public sealed class LogCleanupResult
{
    public int Deleted { get; internal set; }
    public int Failed { get; internal set; }
    public long Bytes { get; internal set; }
}
