using DdWidget.Models;

namespace DdWidget.Services;

public static class NpcGenerator
{
    public static (WidgetNpcState? State, string? Error) TryGenerate(
        IReadOnlyList<RaceDefinition> races,
        StatMethod statMethod,
        int? avoidRaceIndex,
        Random rng)
    {
        if (races.Count == 0)
        {
            return (null, "No races configured.");
        }

        var lists = new StringListXmlService();
        int raceIndex;
        RaceDefinition race;

        if (races.Count == 1)
        {
            raceIndex = 0;
            race = races[0];
        }
        else
        {
            raceIndex = PickRandomIndex(races.Count, avoidRaceIndex, rng);
            race = races[raceIndex];
        }

        var namesPath = DdWidgetPaths.ResolveConfigPath(race.NamesFile);
        var gendersPath = DdWidgetPaths.ResolveConfigPath(race.GendersFile);
        var featuresPath = DdWidgetPaths.ResolveConfigPath(race.FeaturesFile);

        var namesRes = lists.Load(namesPath);
        if (!namesRes.Success)
        {
            return (null, namesRes.ErrorMessage);
        }

        var gendersRes = lists.Load(gendersPath);
        if (!gendersRes.Success)
        {
            return (null, gendersRes.ErrorMessage);
        }

        var featuresRes = lists.Load(featuresPath);
        if (!featuresRes.Success)
        {
            return (null, featuresRes.ErrorMessage);
        }

        var name = namesRes.Items[rng.Next(namesRes.Items.Count)];
        var gender = gendersRes.Items[rng.Next(gendersRes.Items.Count)];
        var feature = featuresRes.Items[rng.Next(featuresRes.Items.Count)];
        var age = rng.Next(race.AgeMin, race.AgeMax + 1);
        var (str, dex, con, intelligence, wis, cha) = StatRoller.Roll(statMethod, rng);

        var state = WidgetNpcState.Create(
            raceIndex,
            race.Name,
            name,
            gender,
            age,
            feature,
            str,
            dex,
            con,
            intelligence,
            wis,
            cha);

        return (state, null);
    }

    private static int PickRandomIndex(int count, int? avoidIndex, Random rng)
    {
        if (count <= 0)
        {
            return 0;
        }

        if (count == 1)
        {
            return 0;
        }

        if (!avoidIndex.HasValue || avoidIndex.Value < 0 || avoidIndex.Value >= count)
        {
            return rng.Next(count);
        }

        var avoid = avoidIndex.Value;
        int idx;
        do
        {
            idx = rng.Next(count);
        } while (idx == avoid);

        return idx;
    }
}
