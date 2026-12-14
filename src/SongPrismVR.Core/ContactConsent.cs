namespace SongPrismVR.Core;

// Stored outside the game, settings files and exported profiles.
public static class ContactConsent
{
    private const string Record = "songprism-vr-contact-v1";
    private const string FileName = "character-contact-consent.txt";

    private static string UserDirectory()
    {
        string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        if (string.IsNullOrWhiteSpace(local)) throw new IOException("No user profile.");
        return Path.Combine(local, "SongPrismVR");
    }

    public static bool IsAccepted(string? directory = null)
    {
        try
        {
            string path = Path.Combine(directory ?? UserDirectory(), FileName);
            if (!File.Exists(path)) return false;
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read, 32);
            if (stream.Length != Record.Length) return false;
            foreach (char c in Record)
                if (stream.ReadByte() != c) return false;
            return stream.ReadByte() == -1;
        }
        catch { return false; }
    }

    public static bool TryAccept(string? directory = null)
    {
        string? temporary = null;
        try
        {
            string root = directory ?? UserDirectory();
            Directory.CreateDirectory(root);
            string path = Path.Combine(root, FileName);
            temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            File.WriteAllText(temporary, Record);
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
            if (IsAccepted(root)) return true;
            File.Delete(path);
        }
        catch { }
        finally
        {
            try { if (temporary != null) File.Delete(temporary); } catch { }
        }
        return false;
    }
}
