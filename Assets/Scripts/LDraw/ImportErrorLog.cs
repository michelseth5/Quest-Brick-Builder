using System;
using System.IO;
using System.Text;
using LDrawImport;
using UnityEngine;

/// <summary>
/// Appends set imports to one persistent text file so failures and stand-ins can be pulled off the headset
/// with adb. The file is capped so repeated imports cannot grow it without bound.
/// </summary>
public static class ImportErrorLog
{
    public const int MaxBytes = 200 * 1024;

    /// <summary>The file imports are appended to (the editor's own persistent data folder when in the editor).</summary>
    public static string LogPath => System.IO.Path.Combine(Application.persistentDataPath, "import-errors.log");

    /// <summary>Appends one report block. Returns the path written to (also on failure, after a warning).</summary>
    public static string Write(ImportReport report, string path = null)
    {
        path = path ?? LogPath;
        try
        {
            string folder = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(folder))
                Directory.CreateDirectory(folder);
            File.AppendAllText(path, ImportReportText.FormatBlock(report), new UTF8Encoding(false));
            CapToTail(path);
        }
        catch (Exception e)
        {
            Debug.LogWarning("Couldn't write the import-errors log: " + e.Message);
        }
        return path;
    }

    // Keeps the file at or under MaxBytes, starting at a line boundary when there is one in the tail. Works on
    // UTF-8 bytes so no character is cut; a fragment of a line that alone exceeds the cap is acceptable.
    static void CapToTail(string path)
    {
        if (new FileInfo(path).Length <= MaxBytes)
            return;

        byte[] bytes = File.ReadAllBytes(path);
        int start = bytes.Length - MaxBytes;
        int newline = Array.IndexOf(bytes, (byte)'\n', start);
        if (newline >= 0 && newline < bytes.Length - 1)
        {
            start = newline + 1;
        }
        else if (newline == bytes.Length - 1 && newline > start)
        {
            // The newline is the file's last byte, so starting after it would empty the file. Keep the whole
            // last line instead when it fits: start after the newline that precedes it.
            int previous = Array.LastIndexOf(bytes, (byte)'\n', newline - 1, newline - start);
            if (previous >= start)
                start = previous + 1;
        }

        var tail = new byte[bytes.Length - start];
        Array.Copy(bytes, start, tail, 0, tail.Length);
        File.WriteAllBytes(path, tail);
    }
}
