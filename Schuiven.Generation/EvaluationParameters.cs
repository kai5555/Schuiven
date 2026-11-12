namespace Schuiven.Generation;

// The weights of the difficulty score as dashboard settings, shared by every generator
public static class EvaluationParameters
{
    public static IEnumerable<GeneratorParameter> Create() => new[]
    {
        new GeneratorParameter("w-moves", "Gewicht: zetten", 1, 0, 20,
            "Punten per zet in de kortste oplossing."),
        new GeneratorParameter("w-pushes", "Gewicht: duwen", 3, 0, 20,
            "Punten per duw in de oplossing."),
        new GeneratorParameter("w-search", "Gewicht: zoekwerk", 10, 0, 50,
            "Punten per vertienvoudiging van het aantal toestanden dat de solver bekijkt (log10)."),
        new GeneratorParameter("w-boxes", "Gewicht: verschillende geduwde dozen", 0, 0, 50,
            "Punten per doos die de oplossing minstens één keer duwt."),
        new GeneratorParameter("w-detour", "Gewicht: omweg", 0, 0, 20,
            "Punten per zet die de oplossing langer is dan de kortste wandeling rond de muren, zonder dozen."),
        new GeneratorParameter("w-unused", "Strafpunten: ongebruikte dozen", 0, 0, 20,
            "Punten AFTREK per doos die de oplossing nooit duwt. Tegen werelden vol overbodige dozen."),
    };

    public static EvaluationWeights ReadWeights(IReadOnlyList<GeneratorParameter> parameters) => new(
        Moves: parameters.Get("w-moves"),
        Pushes: parameters.Get("w-pushes"),
        Search: parameters.Get("w-search"),
        DistinctBoxes: parameters.Get("w-boxes"),
        Detour: parameters.Get("w-detour"),
        UnusedBoxes: parameters.Get("w-unused"));

}