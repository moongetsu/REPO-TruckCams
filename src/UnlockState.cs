#nullable enable
using System.Collections.Generic;

namespace TruckHelmetCams;

public enum UnlockMode
{
    AnyMemberUnlocked,
    AllMembersUnlocked,
    TeamShare,
    Free
}

internal static class UnlockState
{
    public static bool HasPlayerBoughtCam(PlayerAvatar? player)
    {
        if (player == null) return false;
        return HelmetCamShopUpgrade.GetPlayerLevel(player) > 0;
    }

    public static bool IsTvUnlocked(List<PlayerAvatar> players)
    {
        switch (Plugin.UnlockModeConfig.Value)
        {
            case UnlockMode.Free:
                return true;
            case UnlockMode.AnyMemberUnlocked:
            case UnlockMode.TeamShare:
                foreach (var p in players)
                    if (HasPlayerBoughtCam(p)) return true;
                return false;
            case UnlockMode.AllMembersUnlocked:
                if (players.Count == 0) return false;
                foreach (var p in players)
                    if (!HasPlayerBoughtCam(p)) return false;
                return true;
            default:
                return true;
        }
    }

    public static int GetEffectiveCamLevel(PlayerAvatar? target, List<PlayerAvatar> players)
    {
        if (Plugin.UnlockModeConfig.Value == UnlockMode.Free)
            return 5;

        if (Plugin.UnlockModeConfig.Value == UnlockMode.TeamShare)
        {
            int teamMax = 0;
            foreach (var p in players)
                teamMax = UnityEngine.Mathf.Max(teamMax, HelmetCamShopUpgrade.GetPlayerLevel(p));
            return UnityEngine.Mathf.Clamp(teamMax, 1, 5);
        }

        return UnityEngine.Mathf.Clamp(HelmetCamShopUpgrade.GetPlayerLevel(target), 1, 5);
    }

    public static bool HasHelmetCam(PlayerAvatar? player, List<PlayerAvatar> players)
    {
        if (player == null) return false;
        switch (Plugin.UnlockModeConfig.Value)
        {
            case UnlockMode.Free:
                return true;
            case UnlockMode.TeamShare:
                return IsTvUnlocked(players);
            case UnlockMode.AnyMemberUnlocked:
                return HasPlayerBoughtCam(player);
            case UnlockMode.AllMembersUnlocked:
                return IsTvUnlocked(players) && HasPlayerBoughtCam(player);
            default:
                return true;
        }
    }
}
