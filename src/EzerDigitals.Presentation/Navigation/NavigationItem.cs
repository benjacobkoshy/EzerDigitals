namespace EzerDigitals.Presentation.Navigation;

/// <summary>An entry in the sidebar.</summary>
/// <param name="Title">Text shown in the sidebar.</param>
/// <param name="IconGlyph">A glyph from the Segoe Fluent Icons / Segoe MDL2 Assets font.</param>
/// <param name="ViewModelType">The page view model to navigate to.</param>
public sealed record NavigationItem(string Title, string IconGlyph, Type ViewModelType);
