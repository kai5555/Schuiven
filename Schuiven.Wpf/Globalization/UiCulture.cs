using System.Globalization;
using System.Windows;
using System.Windows.Markup;

namespace Schuiven.Wpf.Globalization;

// One culture for the whole app: numbers and dates match the Dutch texts,
// whatever the regional settings of the PC are
public static class UiCulture
{
    public static void Apply(string name = "nl-BE")
    {
        var culture = CultureInfo.GetCultureInfo(name);

        // C# formatting ($"{x:N0}", ToString), on this thread and on every new one (Task.Run)
        CultureInfo.CurrentCulture = culture;
        CultureInfo.CurrentUICulture = culture;
        CultureInfo.DefaultThreadCurrentCulture = culture;
        CultureInfo.DefaultThreadCurrentUICulture = culture;

        // WPF bindings ignore the above and use en-US by default; this sets their language for every element.
        // May only be called once per app, before the first window is created.
        FrameworkElement.LanguageProperty.OverrideMetadata(
            typeof(FrameworkElement),
            new FrameworkPropertyMetadata(XmlLanguage.GetLanguage(culture.IetfLanguageTag)));
    }
}