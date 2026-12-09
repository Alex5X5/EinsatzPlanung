namespace Einsatzplanung.GUI.Controls.DynamicSvg;

using Avalonia;
using Avalonia.Collections;
using Avalonia.Controls;
using Avalonia.Media;
using Avalonia.Platform;
using Avalonia.Svg.Skia;
using Avalonia.Threading;

using System;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Text.RegularExpressions;

public partial class DynamicSvg : UserControl {
	
	private static readonly TimeSpan RapidChangeThreshold = TimeSpan.FromMilliseconds(10);
	private static readonly TimeSpan DeferDuration = TimeSpan.FromMilliseconds(300);
	private long lastUpdateTimestamp;
	private bool hasPathChanged;
	private bool deferring;
	private DispatcherTimer? deferTimer;

	// Matches $name (letters, digits, underscore, dash)
	private static readonly Regex PlaceholderRegex =
		new(@"\$([A-Za-z_][\w\-]*)", RegexOptions.Compiled);

	public static readonly StyledProperty<string?> PathProperty =
		AvaloniaProperty.Register<DynamicSvg, string?>(nameof(Path));

	public static readonly StyledProperty<AvaloniaList<SvgOverride>> OverridesProperty =
		AvaloniaProperty.Register<DynamicSvg, AvaloniaList<SvgOverride>>(nameof(Overrides));
	public static readonly StyledProperty<Stretch> StretchProperty =
		Image.StretchProperty.AddOwner<DynamicSvg>();

	private readonly Image _image = new();
	private string? _originalSvg;
	private SvgImage? _currentImage;

	static DynamicSvg() {
		PathProperty.Changed.AddClassHandler<DynamicSvg>((c, e) => c.OnPathChanged());
		OverridesProperty.Changed.AddClassHandler<DynamicSvg>((c, e) => c.OnOverridesChanged(e));
	}

	public DynamicSvg() {
		Content = _image;
		_image.Bind(Image.StretchProperty, this.GetObservable(StretchProperty));
		// Own instance per control so XAML can just add entries
		SetCurrentValue(OverridesProperty, new AvaloniaList<SvgOverride> { ResetBehavior = ResetBehavior.Remove });
	}

	/// <summary>Path/URI of the SVG file (avares://... or a file path).</summary>
	public string? Path {
		get => GetValue(PathProperty);
		set => SetValue(PathProperty, value);
	}

	/// <summary>Key (without the leading $) → color.</summary>
	public AvaloniaList<SvgOverride> Overrides {
		get => GetValue(OverridesProperty);
		set => SetValue(OverridesProperty, value);
	}

	public Stretch Stretch {
		get => GetValue(StretchProperty);
		set => SetValue(StretchProperty, value);
	}

	private void OnPathChanged() {
		_originalSvg = LoadSvgText(Path);
		if(DoesNotDefer())
			Render();
	}

	private bool DoesNotDefer() {
		if (deferring)
			return false;
		var now = Stopwatch.GetTimestamp();
		var sinceLast = Stopwatch.GetElapsedTime(lastUpdateTimestamp, now);
		lastUpdateTimestamp = now;
		if (sinceLast < RapidChangeThreshold) {
			StartDeferral();
			return false;
		}
		return true;
	}

	private void StartDeferral() {
		Console.WriteLine("start deferral");
		deferring = true;
		deferTimer ??= new DispatcherTimer { Interval = DeferDuration };
		deferTimer.Tick -= OnDeferTimerTick;
		deferTimer.Tick += OnDeferTimerTick;
		deferTimer.Start();
	}

	private void OnDeferTimerTick(object? sender, EventArgs e) {
		deferTimer?.Stop();
		deferring = false;
		Render();
	}

	private void OnOverridesChanged(AvaloniaPropertyChangedEventArgs e) {
		if (e.OldValue is AvaloniaList<SvgOverride> oldList) {
			oldList.CollectionChanged -= OnOverridesCollectionChanged;
			Detach(oldList);
		}

		if (e.NewValue is AvaloniaList<SvgOverride> newList) {
			newList.CollectionChanged += OnOverridesCollectionChanged;
			Attach(newList);
		}
		if (DoesNotDefer())
			Render();
	}

	private void OnOverridesCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) {
		if (e.OldItems is not null)
			Detach(e.OldItems.OfType<SvgOverride>());
		if (e.NewItems is not null)
			Attach(e.NewItems.OfType<SvgOverride>());
		if (DoesNotDefer())
			Render();
	}

	private void Attach(IEnumerable<SvgOverride> items) {
		foreach (var item in items) {
			item.PropertyChanged += OnOverridePropertyChanged;

			// Makes DataContext / bindings / styles flow into the override objects
			if (item.Parent is null) {
				((ISetLogicalParent)item).SetParent(this);
				LogicalChildren.Add(item);
			}
		}
	}

	private void Detach(IEnumerable<SvgOverride> items) {
		foreach (var item in items) {
			item.PropertyChanged -= OnOverridePropertyChanged;

			if (ReferenceEquals(item.Parent, this)) {
				LogicalChildren.Remove(item);
				((ISetLogicalParent)item).SetParent(null);
			}
		}
	}

	private void OnOverridePropertyChanged(object? sender, AvaloniaPropertyChangedEventArgs e) {
		if (e.Property == SvgOverride.KeyProperty || e.Property == SvgOverride.ValueProperty)
			if (DoesNotDefer())
				Render();
	}

	private void Render() {
		if (deferring)
			return;

		if (string.IsNullOrEmpty(_originalSvg)) {
			_image.Source = null;
			DisposeCurrent();
			return;
		}

		// Later entries win if a key appears twice
		var lookup = Overrides?
			.Where(o => !string.IsNullOrEmpty(o.Key))
			.GroupBy(o => o.Key!)
			.ToDictionary(g => g.Key, g => g.Last().Value);

		var svg = lookup is null || lookup.Count == 0
			? _originalSvg
			: PlaceholderRegex.Replace(_originalSvg, m =>
				lookup.TryGetValue(m.Groups[1].Value, out var color)
					? ToSvgColor(color)
					: m.Value); // unknown placeholders stay untouched
		try {
			var newImage = new SvgImage { Source = SvgSource.LoadFromSvg(svg) };
			_image.Source = newImage;
			DisposeCurrent();
			_currentImage = newImage;
		} catch (Exception ex) {
			Debug.WriteLine($"DynamicSvg: failed to render SVG: {ex}");
		}
	}

	private void DisposeCurrent() {
		(_currentImage?.Source as IDisposable)?.Dispose();
		_currentImage = null;
	}

	private static string ToSvgColor(Color c) =>
		c.A == 255
			? $"#{c.R:X2}{c.G:X2}{c.B:X2}"
			: FormattableString.Invariant($"rgba({c.R},{c.G},{c.B},{c.A / 255.0:0.###})");

	private static string? LoadSvgText(string? path) {
		if (string.IsNullOrWhiteSpace(path))
			return null;

		try {
			if (Uri.TryCreate(path, UriKind.Absolute, out var uri)) {
				if (uri.Scheme == "avares") {
					using var stream = AssetLoader.Open(uri);
					using var reader = new StreamReader(stream);
					return reader.ReadToEnd();
				}
				if (uri.IsFile)
					return File.ReadAllText(uri.LocalPath);
			}
			return File.ReadAllText(path);
		} catch (Exception ex) {
			Debug.WriteLine($"DynamicSvg: failed to load '{path}': {ex}");
			return null;
		}
	}

	protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) {
		base.OnDetachedFromVisualTree(e);
		deferTimer?.Stop();
		deferring = false;
		DisposeCurrent();
	}
}