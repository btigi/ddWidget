namespace DdWidget.Services;

public static class StatRoller
{
    public static (int Str, int Dex, int Con, int Int, int Wis, int Cha) Roll(StatMethod method, Random rng)
    {
        return (
            RollOne(method, rng),
            RollOne(method, rng),
            RollOne(method, rng),
            RollOne(method, rng),
            RollOne(method, rng),
            RollOne(method, rng));
    }

    private static int RollOne(StatMethod method, Random rng) =>
        method switch
        {
            StatMethod.ThreeD6 => rng.Next(1, 7) + rng.Next(1, 7) + rng.Next(1, 7),
            StatMethod.FourD6DropLowest => Roll4d6DropLowest(rng),
            _ => Roll4d6DropLowest(rng)
        };

    private static int Roll4d6DropLowest(Random rng)
    {
        var rolls = new int[4];
        for (var i = 0; i < 4; i++)
        {
            rolls[i] = rng.Next(1, 7);
        }

        Array.Sort(rolls);
        return rolls[1] + rolls[2] + rolls[3];
    }
}
