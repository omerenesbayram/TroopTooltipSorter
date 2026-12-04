using System;
using HarmonyLib;
using TaleWorlds.CampaignSystem.Roster;
using TaleWorlds.CampaignSystem.ViewModelCollection;
using TaleWorlds.Library;

namespace TroopTooltipSorter.Patches;

/// <summary>
/// Builds the troop list for party, army, garrison and prisoner tooltips on the campaign map.
/// Vanilla walks the roster in storage order, so we hand it a sorted copy to render instead.
/// </summary>
[HarmonyPatch(typeof(TooltipRefresherCollection), "AddPartyTroopProperties")]
internal static class SortTroopTooltipPatch
{
    private static bool _loggedFailure;

    private static void Prefix(ref TroopRoster troopRoster)
    {
        if (troopRoster == null || troopRoster.Count < 2)
        {
            return;
        }

        try
        {
            troopRoster = HeadcountSorter.SortedCopy(troopRoster);
        }
        catch (Exception e)
        {
            // Tooltips refresh constantly, so a failure here would otherwise flood the log.
            if (!_loggedFailure)
            {
                _loggedFailure = true;
                Debug.PrintError($"{SubModule.ModuleName}: could not sort troop tooltip, falling back to vanilla order. {e}", e.StackTrace);
            }
        }
    }
}
