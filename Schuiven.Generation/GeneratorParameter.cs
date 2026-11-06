using System.ComponentModel;

namespace Schuiven.Generation;

// One setting of a generator, described generically: the dashboard can show and edit
// the settings of any generator without knowing which algorithm it is
public sealed class GeneratorParameter : INotifyPropertyChanged
{
    private double _value;

    public GeneratorParameter(string key, string label, double value, double minimum, double maximum, string description)
    {
        Key = key;
        Label = label;
        Minimum = minimum;
        Maximum = maximum;
        Description = description;
        _value = Math.Clamp(value, minimum, maximum);
    }

    public string Key { get; }          // used in code to read the value
    public string Label { get; }        // shown in the dashboard
    public string Description { get; }  // tooltip: what this setting does
    public double Minimum { get; }
    public double Maximum { get; }

    // Whole numbers only, always within the limits
    public double Value
    {
        get => _value;
        set
        {
            var clamped = Math.Clamp(Math.Round(value), Minimum, Maximum);
            if (clamped == _value) return;
            _value = clamped;
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Value)));
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;
}

public static class GeneratorParameterExtensions
{
    public static double Get(this IReadOnlyList<GeneratorParameter> parameters, string key) =>
        parameters.Single(p => p.Key == key).Value;
}