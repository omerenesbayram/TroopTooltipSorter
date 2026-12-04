using System.Collections.Generic;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Roster;

namespace TroopTooltipSorter.Patches;

/// <summary>
/// The one place troop ordering is decided. Every tooltip patch sorts through this, so changing
/// how troops are ranked is a change to <see cref="Compare"/> alone.
///
/// Heroes are never sorted - they render in their own block and the game puts the party leader
/// first - so each entry point keeps them in front and orders only the troops behind them.
/// </summary>
internal static class HeadcountSorter
{
    /// <summary>
    /// Descending headcount, then elites ahead of chaff, then name. That last step matters:
    /// List.Sort is unstable, so without it the order could jitter as a tooltip redraws.
    /// </summary>
    internal static int Compare(TroopRosterElement a, TroopRosterElement b)
    {
        int byCount = b.Number.CompareTo(a.Number);
        if (byCount != 0)
        {
            return byCount;
        }

        int byTier = (b.Character?.Tier ?? 0).CompareTo(a.Character?.Tier ?? 0);
        if (byTier != 0)
        {
            return byTier;
        }

        return string.CompareOrdinal(a.Character?.Name?.ToString(), b.Character?.Name?.ToString());
    }

    /// <summary>
    /// A throwaway copy of the roster in display order, for the tooltips that are rendered from
    /// a roster rather than from finished rows. The original is untouched, so there is no
    /// gameplay effect.
    /// </summary>
    internal static TroopRoster SortedCopy(TroopRoster source)
    {
        var heroes = new List<TroopRosterElement>();
        var troops = new List<TroopRosterElement>();

        for (int i = 0; i < source.Count; i++)
        {
            TroopRosterElement element = source.GetElementCopyAtIndex(i);
            if (element.Character == null)
            {
                continue;
            }

            (element.Character.IsHero ? heroes : troops).Add(element);
        }

        troops.Sort(Compare);

        TroopRoster sorted = TroopRoster.CreateDummyTroopRoster();
        foreach (TroopRosterElement hero in heroes)
        {
            Append(sorted, hero);
        }

        foreach (TroopRosterElement troop in troops)
        {
            Append(sorted, troop);
        }

        return sorted;
    }

    /// <summary>
    /// The roster indices of the non-hero troops, in display order. For tooltips whose rows are
    /// already built and only need rearranging.
    /// </summary>
    internal static List<int> SortedTroopIndices(TroopRoster roster)
    {
        var troops = new List<int>();
        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject character = roster.GetElementCopyAtIndex(i).Character;
            if (character != null && !character.IsHero)
            {
                troops.Add(i);
            }
        }

        troops.Sort((a, b) => Compare(roster.GetElementCopyAtIndex(a), roster.GetElementCopyAtIndex(b)));
        return troops;
    }

    /// <summary>
    /// Every row index of one column in display order: heroes in their original order, then the
    /// sorted troops, then any indices past the roster - the blank filler rows the game pads a
    /// shorter column with, which stay where they are.
    /// </summary>
    internal static int[] DisplayOrder(TroopRoster roster, int rowCount)
    {
        var order = new int[rowCount];
        int next = 0;

        for (int i = 0; i < roster.Count; i++)
        {
            CharacterObject character = roster.GetElementCopyAtIndex(i).Character;
            if (character != null && character.IsHero)
            {
                order[next++] = i;
            }
        }

        foreach (int index in SortedTroopIndices(roster))
        {
            order[next++] = index;
        }

        for (int i = roster.Count; i < rowCount; i++)
        {
            order[next++] = i;
        }

        return order;
    }

    private static void Append(TroopRoster roster, TroopRosterElement element)
    {
        // removeDepleted: false so a zero-count entry survives the copy exactly as it was.
        roster.AddToCounts(
            element.Character,
            element.Number,
            insertAtFront: false,
            woundedCount: element.WoundedNumber,
            xpChange: element.Xp,
            removeDepleted: false);
    }
}
