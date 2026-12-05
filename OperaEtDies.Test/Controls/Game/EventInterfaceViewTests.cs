using System.Windows;
using System.Windows.Controls;
using System.Windows.Documents;
using System.Windows.Media;
using OperaEtDies.Controls;
using OperaEtDies.Controls.Game;
using OperaEtDies.Data;
using OperaEtDies.GameState;

namespace OperaEtDies.Test.Controls.Game;

[TestFixture]
[Apartment(ApartmentState.STA)]
public sealed class EventInterfaceViewTests
{
	[Test]
	public void TheGameScreenShowsTheStoryAndHidesWhatHasntBeenRevealed()
	{
		var narrate = new Step { Kind = StepKind.Narrate, Text = new LongText { Text = "You wake.", Ai = true }, Thought = true };
		var hint = new Step { Kind = StepKind.Hint, Text = new LongText { Text = "Your needs.", Ai = true }, Ui = [UiParts.Needs] };
		var gameData = TestData.CreateGameData(withSchedules: true);
		gameData.Schedules.Events =
		[
			new GameEvent { Id = "wake", Trigger = new OperaEtDies.Data.EventTrigger { On = new EventHappening { UsedUi = UiParts.Start } }, Steps = [hint, narrate], Kind = EventKind.Tutorial },
		];
		var world = GameWorld.CreateNewGame(gameData, TestData.CreatePlayerTraits(gameData), new Random(0));
		using var viewModel = new GameScreenViewModel(world, isDeveloper: true);
		viewModel.ReportUiUsed(UiParts.Start);
		Assume.That(viewModel.CurrentLocation.Story, Is.Not.Null);

		// The game's views find the shared styles in the application's resources, as in the game.
		var application = Application.Current ?? new Application();
		var oldResources = application.Resources;
		try
		{
			// The views are loaded once the shared styles are in place, which they refer to.
			var resources = new ResourceDictionary();
			application.Resources = resources;
			foreach (var path in new[] { "Themes/Default/Default.xaml", "Themes/Shared/Shared.xaml", "Controls/Controls.xaml" })
				resources.MergedDictionaries.Add(new ResourceDictionary { Source = new Uri($"pack://application:,,,/OperaEtDies;component/{path}") });
			Check(viewModel, world);
		}
		finally
		{
			application.Resources = oldResources;
		}
	}

	private static void Check(GameScreenViewModel viewModel, GameWorld world)
	{
		var host = Show(viewModel);

		// The narration is shown in the location, and the parts not revealed yet keep their space or collapse.
		Assert.That(FindAll<TextBlock>(host).Any(x => new TextRange(x.ContentStart, x.ContentEnd).Text == "You wake." && x.FontStyle == FontStyles.Italic && IsShown(x)), Is.True);
		var needs = FindAll<FrameworkElement>(host).Single(x => UiPart.GetId(x) == UiParts.Needs);
		Assert.That(needs.Visibility, Is.EqualTo(Visibility.Hidden));
		var meters = FindAll<FrameworkElement>(host).Where(x => UiPart.GetId(x)?.StartsWith(UiParts.NeedPrefix, StringComparison.Ordinal) == true).ToList();
		Assert.That(meters.Select(x => x.Visibility), Is.Not.Empty.And.All.EqualTo(Visibility.Collapsed));

		// Every part the views hide is one the game knows can be hidden.
		var hiding = FindAll<FrameworkElement>(host).Where(x => UiPart.GetHiding(x) != UiPartHiding.None).Select(x => UiPart.GetId(x)!).ToList();
		Assert.That(hiding.Where(x => !UiParts.IsHidden(x)), Is.Empty);

		// Revealing shows them.
		world.SkipTutorial();
		Assert.That((needs.Visibility, meters[0].Visibility), Is.EqualTo((Visibility.Visible, Visibility.Visible)));

		// Nothing is left waiting to be laid out once the resources are put back, which would happen in a later test.
		((Border) host).Child = null;
		host.UpdateLayout();
	}

	/// <summary>
	/// Lays out the game screen, with its parts of the interface tagged and its hints shown, as the main window does.
	/// </summary>
	private static FrameworkElement Show(GameScreenViewModel viewModel)
	{
		var content = new ContentControl { Content = viewModel };
		var frame = new Border { Child = content };
		UiPart.SetScope(frame, viewModel.UiParts);
		UiPart.SetShowsHints(frame, true);
		var host = new AdornerDecorator { Child = frame };
		var root = new Border { Child = host };
		root.Measure(new Size(1280, 760));
		root.Arrange(new Rect(0, 0, 1280, 760));
		root.UpdateLayout();
		return root;
	}

	/// <summary>
	/// Whether an element and everything around it is visible, since nothing is shown on screen here.
	/// </summary>
	private static bool IsShown(DependencyObject element)
	{
		for (var current = element; current is not null; current = VisualTreeHelper.GetParent(current))
		{
			if (current is UIElement { Visibility: not Visibility.Visible })
				return false;
		}
		return true;
	}

	private static IEnumerable<T> FindAll<T>(DependencyObject parent) where T : DependencyObject
	{
		for (var index = 0; index < VisualTreeHelper.GetChildrenCount(parent); index++)
		{
			var child = VisualTreeHelper.GetChild(parent, index);
			if (child is T match)
				yield return match;
			foreach (var descendant in FindAll<T>(child))
				yield return descendant;
		}
	}
}
