using System;

[Serializable]
public sealed class HimachalRoute
{
    public readonly string Id;
    public readonly string Name;
    public readonly string From;
    public readonly string To;
    public readonly string Scenery;
    public readonly float LengthMetres;
    public readonly float Difficulty;

    public HimachalRoute(
        string id,
        string name,
        string from,
        string to,
        string scenery,
        float lengthMetres,
        float difficulty)
    {
        Id = id;
        Name = name;
        From = from;
        To = to;
        Scenery = scenery;
        LengthMetres = lengthMetres;
        Difficulty = difficulty;
    }

    public static readonly HimachalRoute[] All =
    {
        new HimachalRoute("shimla-kufri", "The Kufri Climb", "Shimla", "Kufri",
            "Pine forest • mountain bends", 1800f, 1f),
        new HimachalRoute("manali-naggar", "Beas Valley Run", "Manali", "Naggar",
            "River valley • orchard slopes", 2400f, 1.25f),
        new HimachalRoute("rampur-sangla", "Kinnaur Highway", "Rampur", "Sangla",
            "High cliffs • Sutlej gorge", 3000f, 1.5f)
    };
}
