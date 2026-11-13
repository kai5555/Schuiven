using System.Windows.Input;
using Schuiven.Generation;
using Schuiven.Wpf.Mvvm;
using System.Collections.ObjectModel;

namespace Project2.ViewModels;

// One started generator: its own cancellation, its own progress and its own Stop button,
// so several can run at the same time
public class GeneratorRunViewModel : ViewModelBase
{
    private readonly IGenerator _generator;
    private readonly CancellationTokenSource _cancellation = new();

    public GeneratorRunViewModel(int number, IGenerator generator)
    {
        Number = number;
        _generator = generator;
        StopCommand = new RelayCommand(Stop, () => IsRunning);
    }

    public int Number { get; }
    public string Title => $"#{Number} {_generator.Name}";
    public string Description => _generator.Description;

    private bool _isRunning;
    public bool IsRunning
    {
        get => _isRunning;
        private set
        {
            if (SetProperty(ref _isRunning, value))
                CommandManager.InvalidateRequerySuggested();
        }
    }

    public ICommand StopCommand { get; }

    // ---------- Progress ----------

    private string _statusText = "Wacht om te starten.";
    public string StatusText
    {
        get => _statusText;
        private set => SetProperty(ref _statusText, value);
    }

    private string _progressText = "";
    public string ProgressText
    {
        get => _progressText;
        private set => SetProperty(ref _progressText, value);
    }

    private string _scoreText = "";
    public string ScoreText
    {
        get => _scoreText;
        private set => SetProperty(ref _scoreText, value);
    }

    // Every progress report, for the chart; grows by one point per 25 evaluated worlds
    public ObservableCollection<ScorePoint> History { get; } = new();

    // ---------- Actions ----------

    // Safe to call at any moment, also more than once or after the run ended
    public void Stop()
    {
        if (IsRunning)
            _cancellation.Cancel();
    }

    // Runs the generator in the background; returns the best world it found, or null
    public async Task<GeneratedWorld?> RunAsync()
    {
        IsRunning = true;
        StatusText = "Bezig met zoeken...";
        var token = _cancellation.Token;

        // Created on the UI thread, so its reports arrive there too
        var progress = new Progress<GeneratorProgress>(ShowProgress);

        try
        {
            var result = await Task.Run(() => _generator.Generate(progress, token));
            bool stopped = token.IsCancellationRequested;

            StatusText = result is null
                ? stopped ? "Gestopt voor er een oplosbare wereld gevonden werd."
                          : "Geen oplosbare wereld gevonden."
                : $"{(stopped ? "Gestopt" : "Klaar")}: beste score {result.Evaluation.Score:0.0}, toegevoegd aan het overzicht.";
            return result;
        }
        catch (Exception ex)
        {
            StatusText = $"Het genereren liep fout: {ex.Message}";
            return null;
        }
        finally
        {
            IsRunning = false;
            _cancellation.Dispose();
        }
    }

    private void ShowProgress(GeneratorProgress report)
    {
        string restart = report.Restart > 0 ? $", herstart {report.Restart}" : "";
        string detail = report.Detail is null ? "" : $", {report.Detail.ToLowerInvariant()}";
        ProgressText = $"{report.Iteration:N0} werelden beoordeeld{restart}{detail}, {report.Elapsed:mm\\:ss}";
        ScoreText = $"Huidige score {report.CurrentScore:0.0}, beste score {report.BestScore:0.0}";
        History.Add(new ScorePoint(report.Iteration, report.CurrentScore, report.BestScore));
    }
}