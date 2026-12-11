using UnityEngine;

public static class CareerProgress
{
    private const string CreditsKey = "hrtc_career_credits";
    private const string ReputationKey = "hrtc_career_reputation";
    private const string UnlockedRouteKey = "hrtc_unlocked_route";

    public static int Credits => PlayerPrefs.GetInt(CreditsKey, 500);
    public static int Reputation => PlayerPrefs.GetInt(ReputationKey, 0);
    public static int UnlockedRoute => PlayerPrefs.GetInt(UnlockedRouteKey, 0);

    public static bool IsUnlocked(int routeIndex)
    {
        return routeIndex >= 0 && routeIndex <= UnlockedRoute;
    }

    public static int CompleteRoute(int routeIndex, int safeDrivingBonus)
    {
        int reward = 150 + routeIndex * 100 + safeDrivingBonus;
        PlayerPrefs.SetInt(CreditsKey, Credits + reward);
        PlayerPrefs.SetInt(ReputationKey, Reputation + 1);
        if (routeIndex >= UnlockedRoute && routeIndex < HimachalRoute.All.Length - 1)
        {
            PlayerPrefs.SetInt(UnlockedRouteKey, routeIndex + 1);
        }

        PlayerPrefs.Save();
        return reward;
    }

    public static void Reset()
    {
        PlayerPrefs.DeleteKey(CreditsKey);
        PlayerPrefs.DeleteKey(ReputationKey);
        PlayerPrefs.DeleteKey(UnlockedRouteKey);
        PlayerPrefs.Save();
    }
}
