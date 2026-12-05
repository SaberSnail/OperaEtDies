using System.Collections.Specialized;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using System.Windows.Shell;
using OperaEtDies.Controls.Game;
using OperaEtDies.GameState;

namespace OperaEtDies.Controls;

/// <summary>
/// How a part of the interface is hidden until the tutorial reveals it.
/// </summary>
public enum UiPartHiding
{
	/// <summary>
	/// It's never hidden.
	/// </summary>
	None,

	/// <summary>
	/// It keeps its space while it's hidden, so nothing moves when it's revealed.
	/// </summary>
	KeepSpace,

	/// <summary>
	/// It takes no space while it's hidden, such as one of a row of icons.
	/// </summary>
	Collapse,
}

/// <summary>
/// Tags parts of the interface with their stable ids (see <see cref="Data.UiParts"/>), which hides them until the tutorial
/// reveals them, if they can be hidden, and lets hints point at them: <c>controls:UiPart.Id="map"</c>, with
/// <c>controls:UiPart.Hiding="KeepSpace"</c>. Which parts are revealed, and the hints, come from the
/// <see cref="UiPartsViewModel"/> set as <c>controls:UiPart.Scope</c> on an element above them, which the elements below
/// it inherit. The element that shows the hints sets <c>controls:UiPart.ShowsHints="True"</c>. The hints are shown one at
/// a time, the first whose first part is shown now: its text goes in a card beside that part, in that element's adorner
/// layer, and each part it's about gets a ring around it, in the part's own adorner layer, so it's clipped as the part is.
/// A part covered by a sheet (inside an element with <c>controls:UiPart.IsCovered</c> true) or hidden isn't shown, so its
/// hint waits, and the next hint whose part is shown is shown instead. A part that's only scrolled out of view still has
/// its hint shown, pinned to the edge of the scrolled area it's past, until it's scrolled into view.
/// A part that's one person's, such as the talk button beside their name, also sets <c>controls:UiPart.Person</c>, so a
/// hint about that person's part points at theirs. A part that's a family's sets <c>controls:UiPart.Family</c> instead, so a
/// hint about one of them points at their family's. The card has a tail pointing at the part, on its side nearest it.
/// A tagged element mustn't set its own Visibility if it can be hidden: tag an element around it instead.
/// </summary>
public static class UiPart
{
	public static readonly DependencyProperty ScopeProperty = DependencyProperty.RegisterAttached("Scope", typeof(UiPartsViewModel), typeof(UiPart),
		new FrameworkPropertyMetadata(null, FrameworkPropertyMetadataOptions.Inherits, OnScopeChanged));

	public static UiPartsViewModel? GetScope(DependencyObject d) => (UiPartsViewModel?) d.GetValue(ScopeProperty);

	public static void SetScope(DependencyObject d, UiPartsViewModel? value) => d.SetValue(ScopeProperty, value);

	public static readonly DependencyProperty IdProperty = DependencyProperty.RegisterAttached("Id", typeof(string), typeof(UiPart), new PropertyMetadata(null, OnIdChanged));

	public static string? GetId(DependencyObject d) => (string?) d.GetValue(IdProperty);

	public static void SetId(DependencyObject d, string? value) => d.SetValue(IdProperty, value);

	public static readonly DependencyProperty PersonProperty = DependencyProperty.RegisterAttached("Person", typeof(Person), typeof(UiPart), new PropertyMetadata(null));

	public static Person? GetPerson(DependencyObject d) => (Person?) d.GetValue(PersonProperty);

	public static void SetPerson(DependencyObject d, Person? value) => d.SetValue(PersonProperty, value);

	public static readonly DependencyProperty FamilyProperty = DependencyProperty.RegisterAttached("Family", typeof(Family), typeof(UiPart), new PropertyMetadata(null));

	public static Family? GetFamily(DependencyObject d) => (Family?) d.GetValue(FamilyProperty);

	public static void SetFamily(DependencyObject d, Family? value) => d.SetValue(FamilyProperty, value);

	public static readonly DependencyProperty HidingProperty = DependencyProperty.RegisterAttached("Hiding", typeof(UiPartHiding), typeof(UiPart),
		new PropertyMetadata(UiPartHiding.None, OnHidingChanged));

	public static UiPartHiding GetHiding(DependencyObject d) => (UiPartHiding) d.GetValue(HidingProperty);

	public static void SetHiding(DependencyObject d, UiPartHiding value) => d.SetValue(HidingProperty, value);

	public static readonly DependencyProperty IsCoveredProperty = DependencyProperty.RegisterAttached("IsCovered", typeof(bool), typeof(UiPart), new PropertyMetadata(false));

	public static bool GetIsCovered(DependencyObject d) => (bool) d.GetValue(IsCoveredProperty);

	public static void SetIsCovered(DependencyObject d, bool value) => d.SetValue(IsCoveredProperty, value);

	public static readonly DependencyProperty ShowsHintsProperty = DependencyProperty.RegisterAttached("ShowsHints", typeof(bool), typeof(UiPart), new PropertyMetadata(false, OnShowsHintsChanged));

	public static bool GetShowsHints(DependencyObject d) => (bool) d.GetValue(ShowsHintsProperty);

	public static void SetShowsHints(DependencyObject d, bool value) => d.SetValue(ShowsHintsProperty, value);

	/// <summary>
	/// Finds the first tagged element with an id that's shown now: loaded, visible, not covered by a sheet, and not scrolled
	/// out of view, or null if there's none.
	/// </summary>
	public static FrameworkElement? FindShown(string id) => FindShown(id, null);

	/// <summary>
	/// Finds the first tagged element with an id that's shown now, as <see cref="FindShown(string)"/> does, and when a
	/// person is given, that's that person's.
	/// </summary>
	public static FrameworkElement? FindShown(string id, Person? person) => s_elements.Where(x => GetId(x) == id && IsPersons(x, person)).FirstOrDefault(IsShown);

	private static void OnIdChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is not FrameworkElement element)
			throw new InvalidOperationException($"{nameof(IdProperty)} can only be set on a {nameof(FrameworkElement)}.");

		element.Loaded -= OnElementLoaded;
		element.Unloaded -= OnElementUnloaded;
		if (e.NewValue is not null)
		{
			element.Loaded += OnElementLoaded;
			element.Unloaded += OnElementUnloaded;
			if (element.IsLoaded)
				s_elements.Add(element);
			if (GetScope(element) is { } scope)
				GetWatcher(element).Watch(scope);
		}
		else
		{
			s_elements.Remove(element);
			if (GetScope(element) is { } scope)
				GetWatcher(element).Unwatch(scope);
		}
		UpdateHidden(element, isRevealing: false);
	}

	private static void OnHidingChanged(DependencyObject d, DependencyPropertyChangedEventArgs e) => UpdateHidden(d, isRevealing: false);

	private static void OnScopeChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is FrameworkElement element && GetId(element) is not null)
		{
			if (e.OldValue is UiPartsViewModel oldScope)
				GetWatcher(element).Unwatch(oldScope);
			if (e.NewValue is UiPartsViewModel newScope)
				GetWatcher(element).Watch(newScope);
			UpdateHidden(element, isRevealing: false);
		}

		if (d is FrameworkElement host && GetShowsHints(host))
			GetHintLayer(host).SetScope(e.NewValue as UiPartsViewModel);
	}

	private static void OnElementLoaded(object sender, RoutedEventArgs e)
	{
		var element = (FrameworkElement) sender;
		s_elements.Add(element);
		UpdateHidden(element, isRevealing: false);
	}

	private static void OnElementUnloaded(object sender, RoutedEventArgs e) => s_elements.Remove((FrameworkElement) sender);

	/// <summary>
	/// Hides an element that can be hidden until its part is revealed, keeping its space or not, or shows it, fading it in
	/// if it's being revealed now.
	/// </summary>
	private static void UpdateHidden(DependencyObject d, bool isRevealing)
	{
		if (d is not UIElement element)
			return;

		var hiding = GetHiding(element);
		var isHidden = hiding != UiPartHiding.None && GetId(element) is { } id && GetScope(element) is { } scope && !scope.IsRevealed(id);
		var wasHidden = element.ReadLocalValue(UIElement.VisibilityProperty) is Visibility.Hidden or Visibility.Collapsed;
		if (isHidden)
			element.SetValue(UIElement.VisibilityProperty, hiding == UiPartHiding.Collapse ? Visibility.Collapsed : Visibility.Hidden);
		else if (wasHidden)
			element.ClearValue(UIElement.VisibilityProperty);
		if (wasHidden && !isHidden && isRevealing)
			Motion.FadeIn(element);
	}

	/// <summary>
	/// Whether an element is shown now: loaded and visible, not inside an element covered by a sheet, and within the view of
	/// every scroll viewer it's in.
	/// </summary>
	private static bool IsShown(FrameworkElement element) => GetPlace(element) is { ScrolledOutOf: null };

	/// <summary>
	/// Finds where the first tagged element with an id (that person's, when one is given) can be seen: the first that's shown
	/// now, or else the first that would be if it were scrolled into view, or null if there's neither.
	/// </summary>
	private static PartPlace? FindPlace(string id, Person? person)
	{
		var places = s_elements.Where(x => GetId(x) == id && IsPersons(x, person)).Select(GetPlace).OfType<PartPlace>().ToList();
		return places.FirstOrDefault(x => x.ScrolledOutOf is null) ?? places.FirstOrDefault();
	}

	/// <summary>
	/// Whether a tagged element is the given person's part, or their family's, or any part when no person is given.
	/// </summary>
	private static bool IsPersons(DependencyObject element, Person? person) =>
		person is null || GetPerson(element) == person || (GetFamily(element) is { } family && family == person.Family);

	/// <summary>
	/// Gets where an element can be seen: loaded and visible, and not inside an element covered by a sheet, either within the
	/// view of every scroll viewer it's in, or scrolled out of the view of one of them that's itself shown. Null if neither.
	/// </summary>
	private static PartPlace? GetPlace(FrameworkElement element)
	{
		if (!element.IsLoaded || !element.IsVisible || element.ActualWidth <= 0 || element.ActualHeight <= 0)
			return null;

		var isSeen = true;
		var subject = element;
		ScrollViewer? scrolledOutOf = null;
		var isBelow = false;
		DependencyObject? current = element;
		while (current is not null && isSeen)
		{
			if (GetIsCovered(current))
			{
				isSeen = false;
			}
			else if (current is ScrollViewer viewer && current != element)
			{
				// Past the first viewer it's scrolled out of, it's that viewer that must be within view.
				var bounds = subject.TransformToAncestor(viewer).TransformBounds(new Rect(subject.RenderSize));
				if (!bounds.IntersectsWith(new Rect(0, 0, viewer.ViewportWidth, viewer.ViewportHeight)))
				{
					isSeen = scrolledOutOf is null;
					scrolledOutOf = viewer;
					isBelow = bounds.Top >= viewer.ViewportHeight || (bounds.Bottom > 0 && bounds.Left >= viewer.ViewportWidth);
					subject = viewer;
				}
			}
			current = VisualTreeHelper.GetParent(current);
		}
		return isSeen ? new PartPlace(element, scrolledOutOf, isBelow) : null;
	}

	/// <summary>
	/// Where a part can be seen: shown, or scrolled out of the view of a scroll viewer, below or past its end, or above it.
	/// </summary>
	private sealed record PartPlace(FrameworkElement Element, ScrollViewer? ScrolledOutOf, bool IsBelow);

	private static Watcher GetWatcher(FrameworkElement element)
	{
		if (element.GetValue(WatcherProperty) is not Watcher watcher)
		{
			watcher = new Watcher(element);
			element.SetValue(WatcherProperty, watcher);
		}
		return watcher;
	}

	private static readonly DependencyProperty WatcherProperty = DependencyProperty.RegisterAttached("Watcher", typeof(Watcher), typeof(UiPart));

	/// <summary>
	/// Follows what's revealed for a tagged element. The scope outlives the elements, such as each location's screen, so
	/// it's listened to weakly.
	/// </summary>
	private sealed class Watcher(FrameworkElement element)
	{
		public void Watch(UiPartsViewModel scope)
		{
			Unwatch(scope);
			WeakEventManager<UiPartsViewModel, EventArgs>.AddHandler(scope, nameof(UiPartsViewModel.RevealedChanged), OnRevealedChanged);
		}

		public void Unwatch(UiPartsViewModel scope) => WeakEventManager<UiPartsViewModel, EventArgs>.RemoveHandler(scope, nameof(UiPartsViewModel.RevealedChanged), OnRevealedChanged);

		private void OnRevealedChanged(object? sender, EventArgs e) => UpdateHidden(element, isRevealing: true);
	}

	private static void OnShowsHintsChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
	{
		if (d is not FrameworkElement host)
			throw new InvalidOperationException($"{nameof(ShowsHintsProperty)} can only be set on a {nameof(FrameworkElement)}.");

		GetHintLayer(host).SetScope((bool) e.NewValue ? GetScope(host) : null);
	}

	private static HintLayer GetHintLayer(FrameworkElement host)
	{
		if (host.GetValue(HintLayerProperty) is not HintLayer layer)
		{
			layer = new HintLayer(host);
			host.SetValue(HintLayerProperty, layer);
		}
		return layer;
	}

	private static readonly DependencyProperty HintLayerProperty = DependencyProperty.RegisterAttached("HintLayer", typeof(HintLayer), typeof(UiPart));

	/// <summary>
	/// Shows a hint of a scope over the element that shows them, the first whose first part is shown: a card beside that
	/// part, and a ring around each part it's about. They follow the parts as the layout changes.
	/// </summary>
	private sealed class HintLayer(FrameworkElement host)
	{
		public void SetScope(UiPartsViewModel? scope)
		{
			if (m_scope is not null)
				((INotifyCollectionChanged) m_scope.Hints).CollectionChanged -= OnHintsChanged;
			m_scope = scope;
			if (m_scope is not null)
				((INotifyCollectionChanged) m_scope.Hints).CollectionChanged += OnHintsChanged;
			Update();
		}

		private void OnHintsChanged(object? sender, NotifyCollectionChangedEventArgs e) => Update();

		// Checked before each frame is drawn, not only after layout passes, since some changes don't lay anything out: a
		// part loaded after the layout pass that showed it, a sheet sliding in by a render transform, or a sheet that covered
		// a part closing.
		private void OnRendering(object? sender, EventArgs e) => Update();

		/// <summary>
		/// Adds and removes the card and rings to match the hint shown and the parts shown now, and places the card and rings.
		/// </summary>
		private void Update()
		{
			var given = m_scope?.Hints.ToList() ?? [];
			var isWatching = given.Count != 0;
			if (isWatching != m_isWatching)
			{
				m_isWatching = isWatching;
				if (isWatching)
					CompositionTarget.Rendering += OnRendering;
				else
					CompositionTarget.Rendering -= OnRendering;
			}
			if (!host.IsLoaded && isWatching)
				return;

			// One at a time: the first whose part is shown, or only scrolled out of view, so a hint about something hidden or
			// covered doesn't hold up the rest.
			var hints = given.Where(x => x.Ui.Count != 0 && FindPlace(x.Ui[0], x.Person) is not null).Take(1).ToList();

			// Rings around each part a hint is about that's shown now.
			var targets = hints.SelectMany(x => x.Ui.Select(y => FindShown(y, x.Person))).OfType<FrameworkElement>().ToHashSet();
			foreach (var (element, ring) in m_rings.Where(x => !targets.Contains(x.Key)).ToList())
			{
				AdornerLayer.GetAdornerLayer(element)?.Remove(ring);
				m_rings.Remove(element);
			}
			foreach (var element in targets.Where(x => !m_rings.ContainsKey(x)))
			{
				if (AdornerLayer.GetAdornerLayer(element) is { } layer)
				{
					var ring = new RingAdorner(element);
					layer.Add(ring);
					m_rings[element] = ring;
					Motion.Pulse(ring);
				}
			}

			// Each ring follows its part where nothing laid it out again, such as while it slides in or once it's resized.
			foreach (var (element, ring) in m_rings)
				ring.Follow();

			// A card for each hint, beside the first part it's about, while it's shown.
			var hostLayer = AdornerLayer.GetAdornerLayer(host);
			foreach (var (hint, card) in m_cards.Where(x => !hints.Contains(x.Key)).ToList())
			{
				hostLayer?.Remove(card);
				m_cards.Remove(hint);
			}
			if (hostLayer is null)
				return;

			foreach (var hint in hints)
			{
				if (!m_cards.TryGetValue(hint, out var card))
				{
					card = new CardAdorner(host, hint);
					hostLayer.Add(card);
					m_cards[hint] = card;
				}
				card.Place(FindPlace(hint.Ui[0], hint.Person));
			}
		}

		private readonly Dictionary<FrameworkElement, RingAdorner> m_rings = [];
		private readonly Dictionary<UiHintViewModel, CardAdorner> m_cards = [];
		private UiPartsViewModel? m_scope;
		private bool m_isWatching;
	}

	/// <summary>
	/// A ring in the accent color around a part of the interface a hint is about. Clicks go through it.
	/// </summary>
	private sealed class RingAdorner : Adorner
	{
		public RingAdorner(UIElement element)
			: base(element)
		{
			IsHitTestVisible = false;
		}

		/// <summary>
		/// Moves and redraws the ring if its part has moved or changed size within the adorner layer since it was last placed.
		/// </summary>
		public void Follow()
		{
			if (VisualTreeHelper.GetParent(this) is not AdornerLayer layer || !AdornedElement.IsVisible || !layer.IsVisible)
				return;

			var bounds = AdornedElement.TransformToVisual(layer).TransformBounds(new Rect(AdornedElement.RenderSize));
			if (bounds != m_bounds)
			{
				m_bounds = bounds;
				layer.Update(AdornedElement);
				InvalidateMeasure();
				InvalidateVisual();
			}
		}

		private Rect? m_bounds;

		protected override void OnRender(DrawingContext drawingContext)
		{
			var brush = TryFindResource("AccentBrush") as Brush ?? Brushes.DarkRed;
			var pen = new Pen(brush, 2);
			pen.Freeze();
			var bounds = new Rect(AdornedElement.RenderSize);
			bounds.Inflate(3, 3);
			drawingContext.DrawRoundedRectangle(null, pen, bounds, 4, 4);
		}
	}

	/// <summary>
	/// The card of a hint, beside the part it's about: to its right if there's room, or else below it, to its left, or above
	/// it, kept within the element showing it, with a tail on that side pointing at the part. While the part is scrolled out
	/// of view, it's pinned inside the edge of the scrolled area the part is past, with its tail pointing that way, until the
	/// part is scrolled into view. It's only shown while the part is, or could be by scrolling. It takes clicks even over the
	/// title bar, where the window would otherwise take them for dragging.
	/// </summary>
	private sealed class CardAdorner : Adorner
	{
		public CardAdorner(FrameworkElement host, UiHintViewModel hint)
			: base(host)
		{
			m_host = host;
			m_presenter = new ContentPresenter { Content = hint };
			m_presenter.SetResourceReference(ContentPresenter.ContentTemplateProperty, "UiHintCardTemplate");
			WindowChrome.SetIsHitTestVisibleInChrome(m_presenter, true);
			m_tail = new DrawingVisual();
			AddVisualChild(m_presenter);
			AddVisualChild(m_tail);
		}

		/// <summary>
		/// Places the card by where the part the hint is about can be seen, or hides it while it can't be (null).
		/// </summary>
		public void Place(PartPlace? place)
		{
			Rect? bounds = null;
			Dock? pinned = null;
			if (place is { Element: var element } && element.IsDescendantOf(m_host))
			{
				var part = element.TransformToAncestor(m_host).TransformBounds(new Rect(element.RenderSize));
				if (place.ScrolledOutOf is { } viewer && viewer.IsDescendantOf(m_host))
				{
					// A point on the edge of the scrolled area the part is past, as near the part as the edge allows.
					var view = viewer.TransformToAncestor(m_host).TransformBounds(new Rect(0, 0, viewer.ViewportWidth, viewer.ViewportHeight));
					var x = Math.Clamp(part.Left + part.Width / 2, view.Left, view.Right);
					bounds = new Rect(x, place.IsBelow ? view.Bottom : view.Top, 0, 0);
					pinned = place.IsBelow ? Dock.Bottom : Dock.Top;
				}
				else if (place.ScrolledOutOf is null)
				{
					bounds = part;
				}
			}

			m_presenter.Visibility = bounds is null ? Visibility.Collapsed : Visibility.Visible;
			if (bounds != m_bounds || pinned != m_pinned)
			{
				m_bounds = bounds;
				m_pinned = pinned;
				InvalidateArrange();
			}
		}

		protected override int VisualChildrenCount => 2;

		// The tail is drawn over the card, so it covers the card's border where they join.
		protected override Visual GetVisualChild(int index) => index == 0 ? m_presenter : m_tail;

		protected override Size MeasureOverride(Size constraint)
		{
			m_presenter.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
			return m_host.RenderSize;
		}

		protected override Size ArrangeOverride(Size finalSize)
		{
			var size = m_presenter.DesiredSize;
			var target = m_bounds ?? default;
			var host = m_host.RenderSize;
			var candidates = new[]
			{
				(Side: Dock.Left, Position: new Point(target.Right + Gap, target.Top)),
				(Side: Dock.Top, Position: new Point(target.Left, target.Bottom + Gap)),
				(Side: Dock.Right, Position: new Point(target.Left - Gap - size.Width, target.Top)),
				(Side: Dock.Bottom, Position: new Point(target.Left, target.Top - Gap - size.Height)),
			};

			// Pinned to the edge of a scrolled area, it sits just inside it, centered on the point it points through.
			var (side, position) = m_pinned is { } pinned
				? (pinned, new Point(target.Left - size.Width / 2, pinned == Dock.Bottom ? target.Top - Gap - size.Height : target.Top + Gap))
				: candidates.FirstOrDefault(x => x.Position.X >= 0 && x.Position.Y >= 0 && x.Position.X + size.Width <= host.Width && x.Position.Y + size.Height <= host.Height, candidates[1]);
			position = new Point(Math.Max(0, Math.Min(position.X, host.Width - size.Width)), Math.Max(0, Math.Min(position.Y, host.Height - size.Height)));
			var card = new Rect(position, size);
			m_presenter.Arrange(card);
			DrawTail(card, side, target);
			return finalSize;
		}

		/// <summary>
		/// Draws the tail on the side of the card facing the part, pointing at the part's middle as nearly as the card's
		/// side allows. It's filled like the card and outlined like its border, except where it joins the card.
		/// </summary>
		private void DrawTail(Rect card, Dock side, Rect target)
		{
			using var context = m_tail.RenderOpen();
			if (m_bounds is null || m_presenter.Visibility != Visibility.Visible || card.Width < TailWidth * 2 || card.Height < TailWidth * 2)
				return;

			var isVertical = side is Dock.Left or Dock.Right;
			const double inset = 6;
			var middle = isVertical
				? Math.Clamp(target.Top + target.Height / 2, card.Top + inset + TailWidth / 2, card.Bottom - inset - TailWidth / 2)
				: Math.Clamp(target.Left + target.Width / 2, card.Left + inset + TailWidth / 2, card.Right - inset - TailWidth / 2);

			// The base sits a little inside the card's edge, over its border.
			const double overlap = 2;
			var (baseStart, baseEnd, tip) = side switch
			{
				Dock.Left => (new Point(card.Left + overlap, middle - TailWidth / 2), new Point(card.Left + overlap, middle + TailWidth / 2), new Point(card.Left - Gap + 3, middle)),
				Dock.Right => (new Point(card.Right - overlap, middle - TailWidth / 2), new Point(card.Right - overlap, middle + TailWidth / 2), new Point(card.Right + Gap - 3, middle)),
				Dock.Top => (new Point(middle - TailWidth / 2, card.Top + overlap), new Point(middle + TailWidth / 2, card.Top + overlap), new Point(middle, card.Top - Gap + 3)),
				_ => (new Point(middle - TailWidth / 2, card.Bottom - overlap), new Point(middle + TailWidth / 2, card.Bottom - overlap), new Point(middle, card.Bottom + Gap - 3)),
			};

			var figure = new PathFigure { StartPoint = baseStart, IsClosed = true, IsFilled = true };
			figure.Segments.Add(new LineSegment(tip, isStroked: true));
			figure.Segments.Add(new LineSegment(baseEnd, isStroked: true));
			figure.Segments.Add(new LineSegment(baseStart, isStroked: false));
			var geometry = new PathGeometry([figure]);
			geometry.Freeze();
			var fill = TryFindResource("PanelBrush") as Brush ?? Brushes.White;
			var pen = new Pen(TryFindResource("AccentBrush") as Brush ?? Brushes.DarkRed, 2) { LineJoin = PenLineJoin.Round };
			pen.Freeze();
			context.DrawGeometry(fill, pen, geometry);
		}

		// The room between the card and the part, which the tail spans, and the width of the tail where it joins the card.
		private const double Gap = 12;
		private const double TailWidth = 14;

		private readonly FrameworkElement m_host;
		private readonly ContentPresenter m_presenter;
		private readonly DrawingVisual m_tail;
		private Rect? m_bounds;
		private Dock? m_pinned;
	}

	private static readonly HashSet<FrameworkElement> s_elements = [];
}
