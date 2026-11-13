namespace Schuiven.Generation;

// Settings for the random start world, shared by every generator
public static class StartWorldParameters
{
    public static IEnumerable<GeneratorParameter> Create() => new[]
    {
        new GeneratorParameter("walls", "Muren in de startwereld (%)", 20, 0, 60,
            "Kans dat een vakje van de willekeurige startwereld een muur is."),
        new GeneratorParameter("boxes", "Dozen in de startwereld (%)", 10, 0, 60,
            "Kans dat een vakje van de willekeurige startwereld een doos is."),
        new GeneratorParameter("seed", "Seed (0 = willekeurig)", 0, 0, 10_000,
            "Met dezelfde seed doet de generator exact hetzelfde: handig om instellingen eerlijk te vergelijken."),
    };

    public static double WallChance(IReadOnlyList<GeneratorParameter> parameters) => parameters.Get("walls") / 100;

    public static double BoxChance(IReadOnlyList<GeneratorParameter> parameters) => parameters.Get("boxes") / 100;

    public static int? Seed(IReadOnlyList<GeneratorParameter> parameters)
    {
        int seed = (int)parameters.Get("seed");
        return seed == 0 ? null : seed;
    }
}