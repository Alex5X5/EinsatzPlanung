namespace Einsatzplanung.GUI.Controls;

using System;
using System.Collections;
using System.Collections.Generic;
using System.Collections.Specialized;
using System.Linq;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Presenters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;

using CommunityToolkit.Mvvm.Input;

using Einsatzplanung.GUI.CodeGenerators.Attributes;

/// <summary>
/// Binds to a list of lists. Every outer list is shown as one <see cref="Border"/> (a "group") that contains
/// its items stacked vertically. Groups are arranged by the active control template.
/// Items can be dragged between groups; dropping between groups creates a new group.
/// Reuses <see cref="ItemMovedEventArgs"/>: "Row" = group index, "Column" = index inside the group.
/// </summary>
[TemplatePart(PartGroupsPanel, typeof(StackPanel))]
public partial class GroupItemsControl : TemplatedControl {
	/// <summary>Name of the horizontal StackPanel in the control template that hosts the group borders.</summary>
	public const string PartGroupsPanel = "PART_GroupsPanel";

	private const double DragThreshold = 4;

	/// <summary>A collection of groups; each group is an IList of items (e.g. ObservableCollection&lt;ObservableCollection&lt;T&gt;&gt;).</summary>
	[BasicStyledProperty]
	private IEnumerable? itemsSource = null;

	/// <summary>Template used to display a single item.</summary>
	[BasicStyledProperty]
	private IDataTemplate? itemTemplate = null;

	[BasicStyledProperty]
	private IBrush insertionIndicatorBrush = Avalonia.Media.Brushes.DodgerBlue;

	[BasicStyledProperty]
	private double draggedItemOpacity = 0.7;

	/// <summary>Space between two neighbouring groups.</summary>
	[BasicStyledProperty]
	private double horizontalSpacing = 20;

	/// <summary>Space between two items inside a group.</summary>
	[BasicStyledProperty]
	private double verticalSpacing = 10;

	/// <summary>
	/// Empty space reserved left of the first and right of the last group. Dropping an item
	/// there (or anywhere further left/right) creates a new group. Set to 0 to disable the extra space.
	/// </summary>
	[BasicStyledProperty]
	private double newGroupDropZoneWidth = 20;

	[BasicStyledProperty]
	private double newGroupDropZoneHeight = 20;

	/// <summary>
	/// Fraction (0..0.5) of a group's height, measured from its top and bottom edge, that counts as
	/// "between two groups" when dragging. Together with the space between the groups this is the drop area
	/// that inserts a new group there. Default 0.1 (10%).
	/// </summary>
	[BasicStyledProperty]
	private double newGroupEdgeFraction = 0.1;

	// ---- group border appearance

	[BasicStyledProperty]
	private IBrush? groupBackground = null;

	[BasicStyledProperty]
	private IBrush groupBorderBrush = Avalonia.Media.Brushes.Gray;

	[BasicStyledProperty]
	private Thickness groupBorderThickness = new Thickness(1);

	[BasicStyledProperty]
	private CornerRadius groupCornerRadius = new CornerRadius(4);

	[BasicStyledProperty]
	private Thickness groupPadding = new Thickness(8);

	/// <summary>Minimum size of a group border, so that empty groups can still be seen / used as drop target.</summary>
	[BasicStyledProperty]
	private double groupMinWidth = 100;

	[BasicStyledProperty]
	private double groupMinHeight = 40;

	/// <summary>
	/// Optional factory for new groups. If null, a group of the same type as the source group is created
	/// (works for ObservableCollection&lt;T&gt; and List&lt;T&gt;).
	/// </summary>
	public Func<IList>? NewGroupFactory { get; set; }

	public event EventHandler<ItemMovedEventArgs>? ItemMoved;

	[BasicStyledProperty]
	private IRelayCommand<ItemMovedEventArgs> itemMovedCommand;

	// ------------------------------------------------------------------ fields

	private StackPanel? _groupsPanel; // from the control template (PART_GroupsPanel)

	private readonly List<INotifyCollectionChanged> _subscribed = new();
	private bool _suppressRebuild;

	// drag state
	private Control? _dragged;
	//private Border? _draggedGroup;
	private int _dragGroup = -1, _dragIndex = -1;
	private Point _pressPoint;
	private bool _dragging;
	private IPointer? _pointer;
	private DropKind _dropKind = DropKind.None;
	private int _dropGroup = -1, _dropIndex = -1;
	private InsertionAdorner? _adorner;

	// ------------------------------------------------------------------ setup

	static GroupItemsControl() {
		// Default template: just the horizontal panel that hosts the groups.
		// Replace the Template (or supply a ControlTheme) to restyle; keep a StackPanel named PART_GroupsPanel.
		TemplateProperty.OverrideDefaultValue<GroupItemsControl>(
			new FuncControlTemplate<GroupItemsControl>((owner, scope) => {
				var panel = new StackPanel { Orientation = Orientation.Horizontal };
				scope.Register(PartGroupsPanel, panel);
				return panel;
			}));
	}

	public GroupItemsControl() {
		AddHandler(PointerPressedEvent, OnPointerPressedTunnel, RoutingStrategies.Tunnel);
		AddHandler(PointerMovedEvent, OnPointerMovedHandler, RoutingStrategies.Bubble | RoutingStrategies.Tunnel, true);
		AddHandler(PointerReleasedEvent, OnPointerReleasedHandler, RoutingStrategies.Bubble | RoutingStrategies.Tunnel, true);
		AddHandler(PointerCaptureLostEvent, (_, _) => ResetDrag(), RoutingStrategies.Bubble, true);
	}

	protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change) {
		base.OnPropertyChanged(change);

		if (change.Property == ItemsSourceProperty) {
			if (change.OldValue is INotifyCollectionChanged oldNcc)
				oldNcc.CollectionChanged -= OnCollectionChanged;
			if (change.NewValue is INotifyCollectionChanged newNcc)
				newNcc.CollectionChanged += OnCollectionChanged;
			Rebuild();
		} else if (change.Property == ItemTemplateProperty
				   || change.Property == HorizontalSpacingProperty
				   || change.Property == VerticalSpacingProperty
				   || change.Property == GroupBackgroundProperty
				   || change.Property == GroupBorderBrushProperty
				   || change.Property == GroupBorderThicknessProperty
				   || change.Property == GroupCornerRadiusProperty
				   || change.Property == GroupPaddingProperty
				   || change.Property == GroupMinWidthProperty
				   || change.Property == GroupMinHeightProperty) {
			Rebuild();
		} else if (change.Property == NewGroupDropZoneWidthProperty
				   || change.Property == NewGroupDropZoneHeightProperty
				   || change.Property == PaddingProperty) {
			UpdateZoneMargin();
		}
	}

	protected override void OnApplyTemplate(TemplateAppliedEventArgs e) {
		base.OnApplyTemplate(e);

		ResetDrag();
		UnsubscribeGroups();
		_groupsPanel?.Children.Clear(); // old template's panel

		_groupsPanel = e.NameScope.Find<StackPanel>(PartGroupsPanel);
		UpdateZoneMargin();
		Rebuild();
	}

	public override void Render(DrawingContext context) {
		// TemplatedControl does not paint its own Background.
		if (Background != null)
			context.FillRectangle(Background, new Rect(Bounds.Size));
		base.Render(context);
	}

	protected override void OnAttachedToVisualTree(VisualTreeAttachmentEventArgs e) {
		base.OnAttachedToVisualTree(e);
		if (ItemsSource is INotifyCollectionChanged ncc) {
			ncc.CollectionChanged -= OnCollectionChanged;
			ncc.CollectionChanged += OnCollectionChanged;
		}
		Rebuild();
	}

	protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e) {
		ResetDrag();
		if (ItemsSource is INotifyCollectionChanged ncc)
			ncc.CollectionChanged -= OnCollectionChanged;
		UnsubscribeGroups();
		base.OnDetachedFromVisualTree(e);
	}

	private void UpdateZoneMargin() {
		if (_groupsPanel is null)
			return;

		// Padding plus the reserved "new group" drop zones around the groups.
		double horizontalZone = Math.Max(0, NewGroupDropZoneWidth);
		double verticalZone = Math.Max(0, NewGroupDropZoneHeight);
		var pad = Padding;
		_groupsPanel.Margin = new Thickness(
			pad.Left + horizontalZone,
			pad.Top + verticalZone,
			pad.Right + horizontalZone,
			pad.Bottom + verticalZone);
	}

	private void OnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e) {
		if (!_suppressRebuild)
			Rebuild();
	}

	// ------------------------------------------------------------------ building the visual groups

	private void UnsubscribeGroups() {
		foreach (var s in _subscribed)
			s.CollectionChanged -= OnCollectionChanged;
		_subscribed.Clear();
	}

	private void Rebuild() {
		ResetDrag();
		UnsubscribeGroups();

		if (_groupsPanel is null)
			return;

		_groupsPanel.Children.Clear();
		_groupsPanel.Spacing = HorizontalSpacing;

		if (ItemsSource is null)
			return;

		foreach (var group in ItemsSource) {
			// Always add a border per group so border index == group index in ItemsSource.
			var itemsPanel = new StackPanel {
				Orientation = Orientation.Vertical,
				Spacing = VerticalSpacing,
			};

			var border = new Border {
				Child = itemsPanel,
				Background = GroupBackground,
				BorderBrush = GroupBorderBrush,
				BorderThickness = GroupBorderThickness,
				CornerRadius = GroupCornerRadius,
				Padding = GroupPadding,
				MinWidth = GroupMinWidth,
				MinHeight = GroupMinHeight,
			};

			if (group is INotifyCollectionChanged ncc) {
				ncc.CollectionChanged += OnCollectionChanged;
				_subscribed.Add(ncc);
			}

			if (group is IEnumerable items && group is not string) {
				foreach (var item in items) {
					itemsPanel.Children.Add(new ContentPresenter {
						Content = item,
						ContentTemplate = ItemTemplate
					});
				}
			}

			_groupsPanel.Children.Add(border);
		}
	}

	// ------------------------------------------------------------------ geometry helpers
	// All rectangles are in the coordinate space of this control and are computed from the
	// untransformed Bounds, so the item currently being dragged still reports its original slot.

	// The groups panel lives inside the template, so find its origin relative to this control.
	private Point PanelOrigin() => _groupsPanel?.TranslatePoint(default, this) ?? default;

	private static StackPanel ItemsPanelOf(Border group) => (StackPanel)group.Child!;

	private Rect GroupRect(Border group) =>
		new(PanelOrigin() + group.Bounds.Position, group.Bounds.Size);

	private Rect ItemRect(Border group, Control item) =>
		new(PanelOrigin() + group.Bounds.Position + ItemsPanelOf(group).Bounds.Position + item.Bounds.Position, item.Bounds.Size);

	private List<Border> GroupBorders() =>
		_groupsPanel?.Children.OfType<Border>().ToList() ?? new List<Border>();

	// ------------------------------------------------------------------ pointer handling

	private void OnPointerPressedTunnel(object? sender, PointerPressedEventArgs e) {
		if (_dragged != null)
			return;
		if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
			return;

		var p = e.GetPosition(this);
		var groups = GroupBorders();
		for (int g = 0; g < groups.Count; g++) {
			var children = ItemsPanelOf(groups[g]).Children;
			for (int i = 0; i < children.Count; i++) {
				if (ItemRect(groups[g], children[i]).Contains(p)) {
					_dragged = children[i];
					_dragGroup = g;
					_dragIndex = i;
					_pressPoint = p;
					_dragging = false;
					return;
				}
			}
		}
	}

	private void OnPointerMovedHandler(object? sender, PointerEventArgs e) {
		if (_dragged is null)
			return;

		if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed) {
			ResetDrag();
			return;
		}

		var p = e.GetPosition(this);

		if (!_dragging) {
			var d = p - _pressPoint;
			if (Math.Sqrt(d.X * d.X + d.Y * d.Y) < DragThreshold)
				return;

			_dragging = true;
			_pointer = e.Pointer;
			e.Pointer.Capture(this);

			// Lift the item
			_dragged.ZIndex = 1000;
			_dragged.Opacity = DraggedItemOpacity;

		}

		_dragged.RenderTransform = new TranslateTransform(p.X - _pressPoint.X, p.Y - _pressPoint.Y);
		UpdateDropTarget(p);
		e.Handled = true;
	}

	private void OnPointerReleasedHandler(object? sender, PointerReleasedEventArgs e) {
		if (_dragged is null)
			return;

		bool wasDragging = _dragging;
		int srcGroup = _dragGroup, srcIndex = _dragIndex;
		var kind = _dropKind;
		int dropGroup = _dropGroup, dropIndex = _dropIndex;
		ResetDrag();

		if (!wasDragging || kind == DropKind.None)
			return;

		e.Handled = true;
		MoveItem(srcGroup, srcIndex, kind, dropGroup, dropIndex);
	}

	// ------------------------------------------------------------------ drop target

	private void UpdateDropTarget(Point p) {

		var groups = GroupBorders();
		if (groups.Count == 0) {
			ClearTarget();
			return;
		}

		var first = GroupRect(groups[0]);
		var last = GroupRect(groups[^1]);
		int srcCount = ItemsPanelOf(groups[_dragGroup]).Children.Count;

		double zone = Math.Max(0, NewGroupDropZoneHeight);

		// Above the top group -> new group at the top.
		if (p.Y < first.Top) {
			SetNewGroupTarget(0, srcCount, new Rect(first.Left, first.Top - zone / 2 - 1.5, first.Width, 3));
			return;
		}

		// Below the bottom group -> new group at the bottom.
		if (p.Y > last.Bottom) {
			SetNewGroupTarget(groups.Count, srcCount, new Rect(last.Left, last.Bottom + zone / 2 - 1.5, last.Width, 3));
			return;
		}

		// The space between groups creates a new level instead of appending to a neighbouring group.
		double fraction = Math.Clamp(NewGroupEdgeFraction, 0, 0.5);
		for (int g = 1; g < groups.Count; g++) {
			var upper = GroupRect(groups[g - 1]);
			var lower = GroupRect(groups[g]);
			double zoneTop = upper.Bottom - upper.Height * fraction;
			double zoneBottom = lower.Top + lower.Height * fraction;

			if (p.Y >= zoneTop && p.Y <= zoneBottom) {
				double yPos = (upper.Bottom + lower.Top) / 2;
				SetNewGroupTarget(g, srcCount, new Rect(upper.Left, yPos - 1.5, upper.Width, 3));
				return;
			}
		}

		// Otherwise, choose the group whose vertical extent contains the pointer, or the nearest group.
		int bestGroup = 0;
		double bestDist = double.MaxValue;
		for (int g = 0; g < groups.Count; g++) {
			var gr = GroupRect(groups[g]);
			double dy = p.Y < gr.Top ? gr.Top - p.Y : p.Y > gr.Bottom ? p.Y - gr.Bottom : 0;
			if (dy < bestDist) {
				bestDist = dy;
				bestGroup = g;
			}
		}

		var group = groups[bestGroup];
		var groupRect = GroupRect(group);
		var children = ItemsPanelOf(group).Children;

		// Insert before or after the topic under the pointer.
		int index = children.Count;
		double y = children.Count > 0
			? ItemRect(group, children[^1]).Bottom
			: groupRect.Top + group.Padding.Top;

		for (int i = 0; i < children.Count; i++) {
			var itemRect = ItemRect(group, children[i]);
			if (p.Y < itemRect.Center.Y) {
				index = i;
				y = itemRect.Top;
				break;
			}
		}

		// These two insertion points leave the dragged item in its current position.
		if (bestGroup == _dragGroup && (index == _dragIndex || index == _dragIndex + 1)) {
			ClearTarget();
			return;
		}

		_dropKind = DropKind.Group;
		_dropGroup = bestGroup;
		_dropIndex = index;
		ShowIndicator(new Rect(groupRect.Left + group.Padding.Left, y - 1.5, Math.Max(0, groupRect.Width - group.Padding.Left - group.Padding.Right), 3));
	}

	/// <summary>Targets a new group inserted at <paramref name="insertAt"/> (index among the existing groups).</summary>
	private void SetNewGroupTarget(int insertAt, int srcCount, Rect indicator) {
		// A lone item moved to a new group right next to its own group would end up where it is.
		if (srcCount == 1 && (insertAt == _dragGroup || insertAt == _dragGroup + 1)) {
			ClearTarget();
			return;
		}

		_dropKind = DropKind.NewGroup;
		_dropGroup = insertAt;
		_dropIndex = 0;
		ShowIndicator(indicator);
	}

	private void ClearTarget() {
		_dropKind = DropKind.None;
		_dropGroup = _dropIndex = -1;
		HideIndicator();
	}

	// ------------------------------------------------------------------ modifying the data

	private static bool IsValidList(IList src) => !src.IsReadOnly && !src.IsFixedSize;

	private static bool IsIndexInList(IList list, int index) => index >= 0 && index < list.Count;

	private void MoveItem(int oldGroupIndex, int oldIndex, DropKind kind, int dropGroupIndex, int dropIndex) {
		if (ItemsSource is not IList groups)
			return;
		if (!IsValidList(groups))
			return;
		if (!IsIndexInList(groups, oldGroupIndex))
			return;
		if (groups[oldGroupIndex] is not IList group)
			return;
		if (!IsValidList(group))
			return;
		if (!IsIndexInList(group, oldIndex))
			return;

		var item = group[oldIndex];
		int newGroup, newIndex;

		_suppressRebuild = true;
		try {
			if (kind == DropKind.Group) {
				if (!IsIndexInList(groups, dropGroupIndex))
					return;
				if (groups[dropGroupIndex] is not IList target)
					return;
				if (!IsValidList(target))
					return;

				if (ReferenceEquals(group, target)) {
					int ni = dropIndex > oldIndex ? dropIndex - 1 : dropIndex;
					if (ni == oldIndex)
						return;
					MoveWithin(group, oldIndex, ni);
					newGroup = oldGroupIndex;
					newIndex = ni;
				} else {
					group.RemoveAt(oldIndex);
					target.Insert(Math.Clamp(dropIndex, 0, target.Count), item);
					if (group.Count == 0)
						RemoveGroup(groups, group);
					newGroup = IndexOfRef(groups, target);
					newIndex = Math.Clamp(dropIndex, 0, target.Count - 1);
				}
			} else { // DropKind.NewGroup: a new group inserted at index dropGroupIndex
				var created = CreateGroup(group);
				if (created is null)
					return;

				group.RemoveAt(oldIndex);
				created.Add(item);
				groups.Insert(Math.Clamp(dropGroupIndex, 0, groups.Count), created);

				if (group.Count == 0)
					RemoveGroup(groups, group);

				newGroup = IndexOfRef(groups, created);
				newIndex = 0;
			}
		} finally {
			_suppressRebuild = false;
			Rebuild();
		}

		var movedArgs = new ItemMovedEventArgs(item, oldGroupIndex, oldIndex, newGroup, newIndex);
		ItemMoved?.Invoke(this, movedArgs);
		if (ItemMovedCommand?.CanExecute(movedArgs) ?? false)
			ItemMovedCommand.Execute(movedArgs);
	}

	private static void MoveWithin(IList list, int oldIndex, int newIndex) {
		// ObservableCollection<T>.Move raises one clean "Move" notification.
		var move = list.GetType().GetMethod("Move", new[] { typeof(int), typeof(int) });
		if (move != null) {
			move.Invoke(list, new object[] { oldIndex, newIndex });
			return;
		}
		var item = list[oldIndex];
		list.RemoveAt(oldIndex);
		list.Insert(newIndex, item);
	}

	private IList? CreateGroup(IList template) {
		if (NewGroupFactory != null)
			return NewGroupFactory();
		try {
			return Activator.CreateInstance(template.GetType()) as IList;
		} catch {
			return null; // set NewGroupFactory for group types without a parameterless constructor
		}
	}

	private static int IndexOfRef(IList list, object value) {
		for (int i = 0; i < list.Count; i++)
			if (ReferenceEquals(list[i], value))
				return i;
		return -1;
	}

	private static void RemoveGroup(IList groups, object group) {
		int i = IndexOfRef(groups, group);
		if (i >= 0)
			groups.RemoveAt(i);
	}

	// ------------------------------------------------------------------ visuals / cleanup

	private void ResetDrag() {
		var dragged = _dragged;
		//var group = _draggedGroup;
		var pointer = _pointer;

		_dragged = null;
		//_draggedGroup = null;
		_pointer = null;
		_dragging = false;
		_dragGroup = _dragIndex = -1;
		_dropKind = DropKind.None;
		_dropGroup = _dropIndex = -1;

		if (dragged != null) {
			dragged.RenderTransform = null;
			dragged.ZIndex = 0;
			dragged.Opacity = 1;
		}
		//if (group != null)
		//	group.ZIndex = 0;

		HideIndicator();

		if (pointer?.Captured == this)
			pointer.Capture(null);
	}

	private void ShowIndicator(Rect rect) {
		if (_adorner is null) {
			var layer = AdornerLayer.GetAdornerLayer(this);
			if (layer is null)
				return;

			_adorner = new InsertionAdorner();
			AdornerLayer.SetAdornedElement(_adorner, this);
			layer.Children.Add(_adorner);
		}

		_adorner.Brush = InsertionIndicatorBrush;
		_adorner.Line = rect;
		_adorner.InvalidateVisual();
	}

	private void HideIndicator() {
		if (_adorner is null)
			return;

		if (_adorner.Parent is Panel layer)
			layer.Children.Remove(_adorner);
		_adorner = null;
	}


	private enum DropKind {
		None, Group, NewGroup
	}


	private sealed class InsertionAdorner : Control {
		public Rect? Line {
			set; get;
		}
		public IBrush? Brush {
			set; get;
		}

		public InsertionAdorner() => IsHitTestVisible = false;

		public override void Render(DrawingContext context) {
			if (Line != null && Brush != null)
				context.DrawRectangle(Brush, null, new RoundedRect(Line.Value, 1.5));
		}
	}
}
