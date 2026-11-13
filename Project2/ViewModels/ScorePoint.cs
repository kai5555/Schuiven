namespace Project2.ViewModels;

// One point of the score chart: after this many evaluated worlds, these were the scores
public sealed record ScorePoint(int Iteration, double Current, double Best);