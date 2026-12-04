using System;
using System.Collections.Generic;
using HarmonyLib;
using TaleWorlds.CampaignSystem;
using TaleWorlds.CampaignSystem.Party;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection.GameMenu.Overlay;
using TaleWorlds.Core;
using TaleWorlds.Core.ViewModelCollection.Information;
using TaleWorlds.Library;

namespace TroopTooltipSorter.Patches;

/// <summary>
/// Builds the troop list behind each side's troop count at the top of the encounter screen.
/// It returns finished rows rather than a roster, so neither map-tooltip patch reaches it.
/// </summary>
[HarmonyPatch(typeof(EncounterMenuOverlayVM), "GetEncounterSideTroopsTooltip")]
internal static class SortEncounterOverlayPatch
{
    private static bool _loggedFailure;

    private static void Postfix(EncounterMenuOverlayVM __instance, BattleSideEnum side, List<TooltipProperty> __result)
    {
        if (__instance == null || __result == null || __result.Count == 0)
        {
            return;
        }

        try
        {
            TroopRoster roster = BuildSideRoster(__instance, side);
            if (roster == null || roster.Count == 0)
            {
                return;
            }

            // Sort first: splitting the summary inserts rows above the troop block and would
            // otherwise shift the indices we are about to reorder.
            SortTroopRows(__result, roster);
            TierSummarySplitter.Split(__result, TierSummarySplitter.TotalsByRowLabel(roster), gateOnExtended: true);
        }
        catch (Exception e)
        {
            if (!_loggedFailure)
            {
                _loggedFailure = true;
                Debug.PrintError($"{SubModule.ModuleName}: could not rebuild the encounter overlay tooltip, leaving it as vanilla. {e}", e.StackTrace);
            }
        }
    }

    /// <summary>
    /// Rebuilds the side's roster exactly as the view model did, so entry N here is the troop
    /// behind row N of the troop block.
    /// </summary>
    private static TroopRoster BuildSideRoster(EncounterMenuOverlayVM overlay, BattleSideEnum side)
    {
        MBBindingList<GameMenuPartyItemVM> sideList =
            side == BattleSideEnum.Attacker ? overlay.AttackerPartyList : overlay.DefenderPartyList;
        if (sideList == null)
        {
            return null;
        }

        TroopRoster roster = TroopRoster.CreateDummyTroopRoster();
        foreach (GameMenuPartyItemVM item in sideList)
        {
            PartyBase party = item?.Party;
            TroopRoster members = party?.MemberRoster;
            if (members == null)
            {
                continue;
            }

            for (int i = 0; i < members.Count; i++)
            {
                TroopRosterElement element = members.GetElementCopyAtIndex(i);
                if (element.Character == null)
                {
                    continue;
                }

                roster.AddToCounts(element.Character, element.Number, insertAtFront: false, element.WoundedNumber);
            }
        }

        return roster;
    }

    /// <summary>
    /// Reorders the trailing non-hero rows. Each row carries its own closure, so the rows
    /// themselves can simply be permuted - there is no second column to keep in step.
    /// </summary>
    private static void SortTroopRows(List<TooltipProperty> rows, TroopRoster roster)
    {
        List<int> troopIndices = HeadcountSorter.SortedTroopIndices(roster);
        int count = troopIndices.Count;
        int start = rows.Count - count;
        if (count < 2 || start < 0)
        {
            return;
        }

        // Guard the layout assumption: the rows must currently be the troops in roster order.
        // If the view model ever changes shape, leave the tooltip alone rather than scramble it.
        var inRosterOrder = new List<int>(troopIndices);
        inRosterOrder.Sort();
        for (int j = 0; j < count; j++)
        {
            CharacterObject character = roster.GetElementCopyAtIndex(inRosterOrder[j]).Character;
            if (rows[start + j]?.DefinitionLabel != character?.Name?.ToString())
            {
                return;
            }
        }

        var original = new TooltipProperty[count];
        for (int j = 0; j < count; j++)
        {
            original[j] = rows[start + j];
        }

        // inRosterOrder[j] is the troop drawn at row start+j; troopIndices is the order we want.
        for (int j = 0; j < count; j++)
        {
            rows[start + j] = original[inRosterOrder.IndexOf(troopIndices[j])];
        }
    }
}
