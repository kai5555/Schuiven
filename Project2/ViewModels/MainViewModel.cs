using Schuiven.Wpf.Mvvm;

namespace Project2.ViewModels;

// The window: a solver tab and a generator tab, each with its own ViewModel
public class MainViewModel : ViewModelBase
{
    public const int SolverTab = 0;

    public MainViewModel(SolverViewModel solver, GeneratorViewModel generator)
    {
        Solver = solver;
        Generator = generator;

        // A found world opens in the solver tab, where it can be solved and replayed
        generator.OpenRequested += definition =>
        {
            Solver.ShowGeneratedWorld(definition);
            SelectedTab = SolverTab;
        };
    }

    public SolverViewModel Solver { get; }
    public GeneratorViewModel Generator { get; }

    private int _selectedTab;
    public int SelectedTab
    {
        get => _selectedTab;
        set => SetProperty(ref _selectedTab, value);
    }
}