using System;
using System.Collections.Generic;
using UnityEngine;

[Serializable]
public sealed class GardenStoryState
{
    public int chapter;
    public int[] progress = Array.Empty<int>();
    public string[] claimed = Array.Empty<string>();
}

/// <summary>
/// Source chapter progression. Actions are recorded only after the owning game system succeeds.
/// Stored content includes later chapters; missing game systems never receive synthetic progress.
/// </summary>
public sealed class GardenStory : MonoBehaviour
{
    public NativeGarden garden;
    public GardenStoryBook book;
    public event Action Changed;
    public event Action<GardenStoryClaimReceipt> Claimed;

    public GardenStoryChapter Current
    {
        get
        {
            Ensure();
            if (!Ready || garden.state.story.chapter >= book.chapters.Length) return null;
            return book.chapters[garden.state.story.chapter];
        }
    }

    bool Ready => garden != null && garden.state != null && book != null && book.chapters != null;

    // Kinds this version can count: Record callers (NativeGarden, GardenExpansion, GardenNeighborOrders,
    // GardenBouquets) and state mapped in TaskProgress. A chapter with any other task waits for its system.
    static readonly string[] RecordedKinds = { "plant", "water", "harvest", "sell", "serve", "observe", "order", "bouquet", "gift", "drain", "plots" };
    static readonly string[] StateKinds = { "plots", "dew", "wisdom", "species" };
    public const string ComingSoonHint = "Kronika: ciąg dalszy wkrótce";
    public static bool Supported(GardenStoryTask task) => task != null && Array.IndexOf(task.stateCheck ? StateKinds : RecordedKinds, task.kind) >= 0;

    /// <summary>An unfinished task of the current chapter cannot be counted yet; it is shown as "coming soon".</summary>
    public bool Waiting
    {
        get
        {
            var chapter = Current;
            if (chapter?.tasks == null) return false;
            for (int i = 0; i < chapter.tasks.Length; i++) if (!Supported(chapter.tasks[i]) && (chapter.tasks[i] == null || TaskProgress(i) < chapter.tasks[i].count)) return true;
            return false;
        }
    }

    public string ProgressHint
    {
        get
        {
            var chapter = Current;
            if (chapter?.tasks == null) return string.Empty;
            if (Waiting) return ComingSoonHint;
            for (int i = 0; i < chapter.tasks.Length; i++) if (TaskProgress(i) < chapter.tasks[i].count) return "Kronika: " + TaskText(i) + " · " + TaskProgress(i) + "/" + chapter.tasks[i].count;
            return "Kronika: odbierz nagrodę";
        }
    }

    public void Ensure()
    {
        if (!Ready) return;
        var state = garden.state.story ?? (garden.state.story = new GardenStoryState());
        state.chapter = Mathf.Clamp(state.chapter, 0, book.chapters.Length);
        if (state.claimed == null) state.claimed = Array.Empty<string>();
        // Recover a save whose reward was already claimed but whose cursor is stale.
        while (state.chapter < book.chapters.Length && Array.IndexOf(state.claimed, book.chapters[state.chapter].id) >= 0)
        {
            state.chapter++;
            state.progress = Array.Empty<int>();
        }
        int length = state.chapter < book.chapters.Length ? book.chapters[state.chapter].tasks?.Length ?? 0 : 0;
        if (state.progress == null || state.progress.Length != length)
        {
            var old = state.progress;
            state.progress = new int[length];
            if (old != null) Array.Copy(old, state.progress, Math.Min(old.Length, length));
        }
        if (state.chapter >= book.chapters.Length) return;
        for (int i = 0; i < length; i++) state.progress[i] = Mathf.Clamp(state.progress[i], 0, book.chapters[state.chapter].tasks[i].count);
    }

    public void Record(string kind, int amount = 1)
    {
        if (string.IsNullOrEmpty(kind) || amount <= 0) return;
        var chapter = Current;
        if (chapter?.tasks == null) return;
        var state = garden.state.story;
        bool changed = false;
        for (int i = 0; i < chapter.tasks.Length; i++)
        {
            var task = chapter.tasks[i];
            if (task.stateCheck || task.kind != kind) continue;
            int next = (int)Math.Min(task.count, (long)state.progress[i] + amount);
            if (next == state.progress[i]) continue;
            state.progress[i] = next;
            changed = true;
        }
        if (changed) Changed?.Invoke();
        // NativeGarden calls RefreshState after successful actions, preserving its coin-flight display.
    }

    public int TaskProgress(int index)
    {
        var chapter = Current;
        if (chapter?.tasks == null || index < 0 || index >= chapter.tasks.Length) return 0;
        var task = chapter.tasks[index];
        if (!task.stateCheck) return garden.state.story.progress[index];
        // Only real, migrated state may satisfy a requirement. Wisdom points are not wisdom level.
        int actual = task.kind == "plots" ? garden.beds?.Length ?? 0 : task.kind == "dew" ? garden.state.dew : task.kind=="wisdom"?garden.WisdomLevel:task.kind=="species"?garden.state.progression?.harvestedSpecies?.Length??0:0;
        return Mathf.Clamp(actual, 0, task.count);
    }

    public string TaskText(int index)
    {
        var chapter = Current;
        return chapter?.tasks != null && index >= 0 && index < chapter.tasks.Length ? chapter.tasks[index].text : string.Empty;
    }

    public bool CanClaim
    {
        get
        {
            var chapter = Current;
            if (chapter?.tasks == null || chapter.tasks.Length == 0 || Array.IndexOf(garden.state.story.claimed, chapter.id) >= 0) return false;
            for (int i = 0; i < chapter.tasks.Length; i++) if (TaskProgress(i) < chapter.tasks[i].count) return false;
            return true;
        }
    }

    public bool Claim()
    {
        if (!CanClaim) return false;
        var chapter = Current;
        var state = garden.state.story;
        var claimed = new List<string>(state.claimed) { chapter.id };
        state.claimed = claimed.ToArray();
        state.chapter++;
        state.progress = Array.Empty<int>();
        Ensure();
        var reward = chapter.reward;
        int oldCoins=garden.state.coins,oldWisdom=garden.state.wisdom,oldDew=garden.state.dew;
        if (reward != null)
        {
            garden.state.wisdom = (int)Math.Min(int.MaxValue, (long)garden.state.wisdom + Math.Max(0, reward.wisdom));
            garden.state.dew = (int)Math.Min(int.MaxValue, (long)garden.state.dew + Math.Max(0, reward.dew));
            if (reward.coins > 0) garden.Reward(garden.halina ? garden.halina.position : garden.transform.position, reward.coins);
        }
        // Copy the actual credited amounts before RefreshState can add a separate level reward.
        var receipt = new GardenStoryClaimReceipt(chapter.id,chapter.title,
            garden.state.coins-oldCoins,garden.state.wisdom-oldWisdom,garden.state.dew-oldDew);
        garden.RefreshState();
        Changed?.Invoke();
        Claimed?.Invoke(receipt);   // dopiero po zaksięgowaniu, postępie i zapisie
        return true;
    }
}
