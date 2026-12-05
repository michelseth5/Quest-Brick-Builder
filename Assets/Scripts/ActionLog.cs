using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Lightweight temporary timing log for the grab/move, trash and undo investigations (tickets 22 and 24).
/// One line per action goes to the Unity log and to action-times.txt next to load-times.txt.
/// </summary>
public static class ActionLog
{
    // Diagnostic only: set to false (or remove this class and its calls) once the timings are settled.
    public static bool Enabled = true;

    const string FileName = "action-times.txt";

    static readonly System.Diagnostics.Stopwatch Clock = new System.Diagnostics.Stopwatch();
    static readonly List<string> Laps = new List<string>();
    static string _action;
    static double _total;
    static bool s_wroteHeader;

    public static void Start(string action)
    {
        if (!Enabled)
            return;
        _action = action;
        _total = 0;
        Laps.Clear();
        Clock.Restart();
    }

    /// <summary>Ends the current stage and starts the next. Does nothing when no action is being timed.</summary>
    public static void Lap(string stage)
    {
        if (!Enabled || _action == null)
            return;
        Clock.Stop();
        double milliseconds = Clock.Elapsed.TotalMilliseconds;
        _total += milliseconds;
        Laps.Add($"{stage} {milliseconds:0.0}");
        Clock.Restart();
    }

    public static void End(string detail)
    {
        if (!Enabled || _action == null)
            return;
        Clock.Stop();
        _total += Clock.Elapsed.TotalMilliseconds;
        string line = $"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {_action}: {detail}; " +
                      $"total {_total:0.0} ms; stages: {string.Join(", ", Laps)}";
        _action = null;
        WriteLine(line);
    }

    /// <summary>Stops timing without logging (e.g. a release that didn't end in the trash).</summary>
    public static void Cancel()
    {
        _action = null;
        _total = 0;
        Laps.Clear();
    }

    /// <summary>A one-off line that is not part of a Start/Lap/End timing.</summary>
    public static void Write(string action, string detail)
    {
        if (!Enabled)
            return;
        WriteLine($"{DateTime.Now:yyyy-MM-dd HH:mm:ss}  {action}: {detail}");
    }

    static void WriteLine(string line)
    {
        Debug.Log("[ActionTimes] " + line);
        try
        {
            string path = Path.Combine(Application.persistentDataPath, FileName);
            if (!s_wroteHeader)
            {
                s_wroteHeader = true;
                File.AppendAllText(path, $"=== action timings {DateTime.Now:yyyy-MM-dd HH:mm:ss} ({SystemInfo.deviceModel}) ===\n");
            }
            File.AppendAllText(path, line + "\n");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Couldn't write {FileName}: {e.Message}");
        }
    }

    /// <summary>Counts that make a timing line comparable with another model or grab mode.</summary>
    public static string Describe(Brick brick)
    {
        if (brick == null)
            return "brick=null";

        int carried = 0;
        foreach (Brick carriedBrick in brick.CarriedBricks)
        {
            if (carriedBrick != null)
                carried++;
        }

        (int lockedPieces, int allPieces) = brick.LockedCount();
        int colliders = brick.GetComponentsInChildren<Collider>(true).Length;
        int renderers = brick.GetComponentsInChildren<Renderer>(true).Length;
        return $"lockedBody={brick.IsLockedBody} sectionLocked={brick.IsSectionLocked} " +
               $"section={brick.LockedSection} collapse={GameSettings.CollapseLocked} " +
               $"pieces={brick.PieceCount} carried={carried} allPieces={allPieces} lockedPieces={lockedPieces} " +
               $"colliders={colliders} renderers={renderers} connectors={brick.Connectors.Count} hand={brick.HeldHand}";
    }

    // When a grab button went down, so the Select event can say how long the grab took to register.
    static readonly float[] s_grabInputAt = { -1f, -1f };
    static readonly string[] s_grabInputName = { "", "" };

    public static void NoteGrabInput(int hand, string button)
    {
        if (!Enabled || hand < 0 || hand > 1)
            return;
        s_grabInputAt[hand] = Time.realtimeSinceStartup;
        s_grabInputName[hand] = button;
    }

    public static string GrabInputAge(int hand)
    {
        if (hand < 0 || hand > 1)
        {
            // Hand tracking or an unknown hand: use whichever controller grab was pressed last.
            hand = s_grabInputAt[0] >= s_grabInputAt[1] ? 0 : 1;
        }
        if (s_grabInputAt[hand] < 0f)
            return "input->select=n/a";
        float milliseconds = (Time.realtimeSinceStartup - s_grabInputAt[hand]) * 1000f;
        if (milliseconds > 5000f)
            return "input->select=n/a (last input over 5 s ago)";
        return $"input->select={milliseconds:0.0} ms ({s_grabInputName[hand]})";
    }
}
