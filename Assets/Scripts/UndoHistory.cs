using System;
using System.Collections.Generic;
using UnityEngine;
using Object = UnityEngine.Object;

/// <summary>
/// Undo for building: each grab records where the moved bricks were (and which model they were bonded
/// into). Undo puts them back. Bricks taken out of a menu are removed again, and trashed bricks come
/// back (they're hidden, not deleted, until they fall out of the history). Each step carries a short
/// description of what it changed, for the "Undone: ..." message.
/// </summary>
public static class UndoHistory
{
    const int MaxSteps = 30;

    public class Step
    {
        internal readonly List<(Brick brick, Transform parent, Vector3 position, Quaternion rotation, Brick.Bond bond)> poses =
            new List<(Brick, Transform, Vector3, Quaternion, Brick.Bond)>();
        internal readonly List<Brick> spawned = new List<Brick>();
        internal Brick trashedRoot;
        internal readonly List<Brick> trashed = new List<Brick>();
        internal string label;
        internal bool unbondOnUndo; // Finish Model: undo leaves every part on its own again
        internal bool lockChange;   // a lock/unlock: undo brings hidden objects back
        internal readonly List<Brick> hidden = new List<Brick>();   // deactivated by the lock, reactivated by Undo
        internal readonly List<Brick> created = new List<Brick>();  // made by the lock, destroyed by Undo
        internal readonly List<(Brick brick, int section)> sections = new List<(Brick, int)>();
    }

    static string Counted(int count, string noun) => count == 1 ? $"1 {noun}" : $"{count} {noun}s";

    // Reference equality: these lists can contain bricks that were just DestroyImmediate'd, and a
    // Unity object that's being destroyed doesn't compare equal to itself the way a normal object does.
    sealed class BrickReference : IEqualityComparer<Brick>
    {
        public static readonly BrickReference Instance = new BrickReference();
        public bool Equals(Brick a, Brick b) => ReferenceEquals(a, b);
        public int GetHashCode(Brick brick) => System.Runtime.CompilerServices.RuntimeHelpers.GetHashCode(brick);
    }

    static bool ContainsReference(List<Brick> bricks, Brick brick)
    {
        for (int i = 0; i < bricks.Count; i++)
        {
            if (ReferenceEquals(bricks[i], brick))
                return true;
        }
        return false;
    }

    static readonly List<Step> Steps = new List<Step>();

    /// <summary>Raised for each trashed brick brought back by Undo.</summary>
    public static event Action<Brick> Restored;

    public static bool CanUndo => Steps.Count > 0;

    /// <summary>Forgets everything (e.g. when starting over).</summary>
    public static void Clear() => Steps.Clear();

    /// <summary>Starts a step remembering where these bricks are now.</summary>
    public static Step RecordMove(IEnumerable<Brick> bricks, string label = null)
    {
        var step = new Step { label = label };
        foreach (Brick brick in bricks)
            AddPose(step, brick, brick.transform.parent);
        step.label ??= $"moving {Counted(step.poses.Count, "brick")}";
        Push(step);
        return step;
    }

    /// <summary>Like <see cref="RecordMove"/>, but Undo unbonds these bricks instead of rejoining their bonds.</summary>
    public static Step RecordUnbond(IEnumerable<Brick> bricks, string label)
    {
        var step = new Step { label = label, unbondOnUndo = true };
        foreach (Brick brick in bricks)
            AddPose(step, brick, brick.transform.parent);
        Push(step);
        return step;
    }

    /// <summary>Remembers a brick's pose relative to the parent it should go back under.</summary>
    public static void AddPose(Step step, Brick brick, Transform parent)
    {
        Transform t = brick.transform;
        Vector3 position = parent != null ? parent.InverseTransformPoint(t.position) : t.position;
        Quaternion rotation = parent != null ? Quaternion.Inverse(parent.rotation) * t.rotation : t.rotation;
        step.poses.Add((brick, parent, position, rotation, brick.CurrentBond));
    }

    /// <summary>A step whose undo removes these newly created bricks.</summary>
    public static Step RecordSpawn(IEnumerable<Brick> bricks, string label = null)
    {
        var step = new Step { label = label };
        step.spawned.AddRange(bricks);
        step.label ??= $"adding {Counted(step.spawned.Count, "brick")}";
        Push(step);
        return step;
    }

    /// <summary>Starts a lock/unlock step. Note what changed, then <see cref="CommitLock"/> it.</summary>
    public static Step BeginLock() => new Step { lockChange = true };

    /// <summary>Pushes a lock/unlock step once its hidden/created objects and sections are recorded.</summary>
    public static void CommitLock(Step step, string label)
    {
        if (step == null)
            return;
        step.label = label;
        Push(step);
    }

    /// <summary>Remembers a brick's lock section before this step changes it.</summary>
    public static void NoteSection(Step step, Brick brick) => step.sections.Add((brick, brick.LockedSection));

    /// <summary>Keeps a brick out of the way for Undo to bring back instead of destroying it.</summary>
    public static void Hide(Step step, Brick brick)
    {
        step.hidden.Add(brick);
        brick.gameObject.SetActive(false);
    }

    /// <summary>Remembers a brick the lock created, for Undo to destroy.</summary>
    public static void NoteCreated(Step step, Brick brick) => step.created.Add(brick);

    /// <summary>The step's bricks went in the trash: undo brings them back (hidden until then).</summary>
    public static void MarkTrashed(Step step, Brick root, IEnumerable<Brick> all, string label = null)
    {
        if (step == null)
        {
            step = new Step();
            Push(step);
        }
        step.trashedRoot = root;
        step.trashed.AddRange(all);
        step.label = label ?? $"trashing {Counted(step.trashed.Count, "part")}";
    }

    /// <summary>Whether the step is "this brick was just taken out of a menu".</summary>
    public static bool IsSpawnOf(Step step, Brick brick) => step != null && step.spawned.Contains(brick);

    /// <summary>Drops a step that can't sensibly be undone (e.g. the brick went onto a wrist).</summary>
    public static void Discard(Step step)
    {
        if (step == null)
            return;
        Forget(step);
        Steps.Remove(step);
    }

    /// <summary>
    /// Drops steps that can no longer be undone because these bricks are gone or committed elsewhere
    /// (stored on a wrist, split as an assembly). A step that still has a hidden trashed model is kept,
    /// minus any stale entries. Lock steps also pass their hidden originals on to older steps.
    /// </summary>
    public static void ForgetBricks(IEnumerable<Brick> bricks)
    {
        if (bricks == null)
            return;

        var removed = new HashSet<Brick>(BrickReference.Instance);
        foreach (Brick brick in bricks)
        {
            if (!ReferenceEquals(brick, null))
                removed.Add(brick);
        }
        if (removed.Count == 0)
            return;

        var pending = new Queue<Brick>(removed);
        while (pending.Count > 0)
        {
            Brick gone = pending.Dequeue();
            for (int i = Steps.Count - 1; i >= 0; i--)
            {
                Step step = Steps[i];

                // A trashed model is hidden, not destroyed: its step must survive so Undo can bring it back.
                if (step.trashedRoot != null && !removed.Contains(step.trashedRoot))
                {
                    step.poses.RemoveAll(pose => pose.brick == null || removed.Contains(pose.brick));
                    step.spawned.RemoveAll(brick => brick == null || removed.Contains(brick));
                    step.trashed.RemoveAll(brick => brick == null || removed.Contains(brick));
                    continue;
                }

                // A normal step that references a replaced brick is dropped whole: a partial move could leave
                // the rest of the group behind.
                bool stale = ReferenceEquals(step.trashedRoot, gone) || References(step, gone);
                if (!stale && step.poses.Count == 0 && step.spawned.Count == 0 && !step.lockChange)
                    stale = true;

                if (!stale)
                    continue;

                Forget(step); // a hidden trashed root that is no longer valid must not be left behind
                Steps.RemoveAt(i);
                foreach (Brick hidden in step.hidden)
                {
                    // Undoing older steps that still point at what this lock hid can't work either.
                    // (Compare by reference: DestroyImmediate may already have run.)
                    if (!ReferenceEquals(hidden, null) && removed.Add(hidden))
                        pending.Enqueue(hidden);
                }
            }
        }
    }

    static bool References(Step step, Brick brick)
    {
        foreach (var pose in step.poses)
        {
            if (ReferenceEquals(pose.brick, brick))
                return true;
        }
        foreach (var (kept, _) in step.sections)
        {
            if (ReferenceEquals(kept, brick))
                return true;
        }
        return ContainsReference(step.spawned, brick)
            || ContainsReference(step.created, brick)
            || ContainsReference(step.hidden, brick);
    }

    /// <summary>
    /// A lock-created brick went somewhere Undo can't recreate (e.g. onto a wrist): commit that lock,
    /// so Undo can't destroy the stored copy, and drop what depended on the hidden originals.
    /// </summary>
    public static void ForgetCreated(Brick brick)
    {
        if (brick == null)
            return;
        foreach (Step step in Steps)
        {
            if (ContainsReference(step.created, brick))
            {
                ForgetBricks(new[] { brick });
                return;
            }
        }
    }

    static void Push(Step step)
    {
        Steps.Add(step);
        while (Steps.Count > MaxSteps)
        {
            Forget(Steps[0]);
            Steps.RemoveAt(0);
        }
    }

    // A step leaving the history: hidden bricks it was keeping are deleted for real.
    static void Forget(Step step)
    {
        if (step.trashedRoot != null && !step.trashedRoot.gameObject.activeSelf)
            DestroyNow(step.trashedRoot.gameObject);
        foreach (Brick brick in step.hidden)
        {
            if (brick != null && !brick.gameObject.activeSelf)
                DestroyNow(brick.gameObject);
        }
    }

    static void DestroyNow(GameObject go)
    {
        if (Application.isPlaying)
            Object.Destroy(go);
        else
            Object.DestroyImmediate(go);
    }

    /// <summary>Undoes the latest step that still applies. Returns its description, or null if none did.</summary>
    public static string Undo()
    {
        while (Steps.Count > 0)
        {
            Step step = Steps[Steps.Count - 1];
            Steps.RemoveAt(Steps.Count - 1);
            if (Apply(step))
                return step.label;
        }
        return null;
    }

    static bool Apply(Step step)
    {
        if (step.lockChange)
        {
            bool lockChanged = false;

            // Destroy what the lock made, then bring back what it hid and restore the old sections.
            foreach (Brick brick in step.created)
            {
                if (brick == null)
                    continue;
                brick.gameObject.SetActive(false);
                DestroyNow(brick.gameObject);
                lockChanged = true;
            }
            foreach (Brick brick in step.hidden)
            {
                if (brick == null)
                    continue;
                brick.gameObject.SetActive(true);
                lockChanged = true;
            }
            foreach ((Brick brick, int section) in step.sections)
            {
                if (brick == null)
                    continue;
                brick.SetLockedSection(section);
                lockChanged = true;
            }
            return lockChanged;
        }

        bool changed = false;

        foreach (Brick brick in step.spawned)
        {
            if (brick == null || brick.IsStored || brick.IsLocked)
                continue;
            brick.NotifyTrashed(); // e.g. the Parts Bin takes it back
            Object.Destroy(brick.gameObject);
            changed = true;
        }

        if (step.trashedRoot != null && !step.trashedRoot.gameObject.activeSelf)
        {
            ActionLog.Start("undo restore");
            string info = ActionLog.Enabled ? $"{ActionLog.Describe(step.trashedRoot)}; trashed={step.trashed.Count}" : null;
            step.trashedRoot.gameObject.SetActive(true);
            ActionLog.Lap("enable");
            foreach (Brick brick in step.trashed)
                Restored?.Invoke(brick);
            ActionLog.Lap("restored event");
            ActionLog.End(info);
            changed = true;
        }

        foreach ((Brick brick, Transform parent, Vector3 position, Quaternion rotation, Brick.Bond bond) in step.poses)
        {
            if (brick == null || brick.IsStored || brick.IsLocked || brick.IsPreview)
                continue;
            Transform t = brick.transform;
            t.SetParent(parent, worldPositionStays: true);
            if (parent != null)
                t.SetPositionAndRotation(parent.TransformPoint(position), parent.rotation * rotation);
            else
                t.SetPositionAndRotation(position, rotation);
            brick.RejoinBond(step.unbondOnUndo ? null : bond);
            changed = true;
        }
        return changed;
    }
}
