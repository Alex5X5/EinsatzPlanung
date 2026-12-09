namespace Einsatzplanung.GUI.Controls.DynamicSvg;

using Avalonia;
using Avalonia.Media;

public class SvgOverride : StyledElement {
	
	public static readonly StyledProperty<string?> KeyProperty =
		AvaloniaProperty.Register<SvgOverride, string?>(nameof(Key));

	public static readonly StyledProperty<Color> ValueProperty =
		AvaloniaProperty.Register<SvgOverride, Color>(nameof(Value));

	public string? Key {
		get => GetValue(KeyProperty);
		set => SetValue(KeyProperty, value);
	}

	public Color Value {
		get => GetValue(ValueProperty);
		set => SetValue(ValueProperty, value);
	}
}