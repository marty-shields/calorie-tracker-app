using CalorieTracker.Core.Data;
using CalorieTracker.UI.Components.Layout;
using CalorieTracker.UI.Screens;
using CalorieTracker.UI.Stories.Stories.Screens;
using Microsoft.AspNetCore.Components.Web;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Shields.UI.Components.Actions;
using Shields.UI.Components.Feedback;

namespace CalorieTracker.UI.Tests.Screens;

public class DashboardViewTests : ComponentTestBase
{
    private static readonly DateOnly Today = DashboardSamples.Today;

    private IRenderedComponent<DashboardView> Render(Core.Summary.DaySummary? summary, Action<ComponentParameterCollectionBuilder<DashboardView>>? more = null, DateOnly? date = null) =>
        Context.Render<DashboardView>(p =>
        {
            p.Add(x => x.Date, date ?? Today).Add(x => x.Today, Today).Add(x => x.Summary, summary);
            more?.Invoke(p);
        });

    /// <summary>Renders the day and taps open every meal that starts folded, for tests about what the meals hold.</summary>
    private IRenderedComponent<DashboardView> RenderOpen(Core.Summary.DaySummary? summary, Action<ComponentParameterCollectionBuilder<DashboardView>>? more = null, DateOnly? date = null)
    {
        var cut = Render(summary, more, date);
        foreach (var meal in Meals.Where(m => ExpandedOf(cut, m) == "false"))
        {
            Tap(cut, meal);
        }

        return cut;
    }

    private static string Text(IRenderedComponent<DashboardView> cut, string testId) => cut.Find($"[data-testid={testId}]").TextContent.Trim();

    private static bool Exists(IRenderedComponent<DashboardView> cut, string testId) => cut.FindAll($"[data-testid={testId}]").Count > 0;

    [Test]
    public void Title_IsCalorieTracker()
    {
        var cut = Render(DashboardSamples.Loaded);

        Assert.That(Text(cut, "screen-title"), Is.EqualTo("Calorie Tracker"));
    }

    [Test]
    public void FirstRun_ShowsTheEmptyStateAndAPlusAndNothingLoggedOnEachMealButNoMacroBarOrTotals()
    {
        var cut = RenderOpen(DashboardSamples.FirstRun);

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-empty-message"), Is.EqualTo("Nothing logged today"));
            Assert.That(Text(cut, "dashboard-empty-hint"), Is.EqualTo("Tap + on a meal to add your first food."));
            Assert.That(Text(cut, "dashboard-ring-value"), Is.EqualTo("2,100"));
            Assert.That(Text(cut, "dashboard-ring-caption"), Is.EqualTo("kcal left"));
            Assert.That(Text(cut, "dashboard-eaten"), Is.EqualTo("0"));
            Assert.That(Text(cut, "dashboard-target"), Is.EqualTo("2,100"));
            foreach (var meal in new[] { "breakfast", "lunch", "dinner", "snacks" })
            {
                Assert.That(Exists(cut, $"meal-{meal}-add"), Is.True, meal);
                Assert.That(Exists(cut, $"meal-{meal}-total"), Is.False, meal);
                Assert.That(Text(cut, $"meal-{meal}-none"), Is.EqualTo("Nothing logged"), meal);
            }

            Assert.That(Exists(cut, "dashboard-share"), Is.False);
        });
    }

    [Test]
    public void Loaded_ShowsTotalsMacrosMealsAndEntries()
    {
        var cut = RenderOpen(DashboardSamples.Loaded);

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-ring-value"), Is.EqualTo("1,338"));
            Assert.That(Text(cut, "dashboard-eaten"), Is.EqualTo("762"));
            Assert.That(Exists(cut, "dashboard-share"), Is.True);
            Assert.That(Text(cut, "dashboard-share-label-0"), Is.EqualTo("Protein 29 g"));
            Assert.That(Text(cut, "meal-breakfast-title"), Is.EqualTo("Breakfast"));
            Assert.That(Text(cut, "meal-lunch-total"), Is.EqualTo("521 kcal"));
            Assert.That(Text(cut, "meal-dinner-none"), Is.EqualTo("Nothing logged"));
            Assert.That(cut.FindAll("[data-testid=meal-breakfast-section] ul .row"), Has.Count.EqualTo(1));
            Assert.That(Text(cut, "entry-4"), Does.Contain("200 ml"));
            Assert.That(Text(cut, "entry-1"), Does.StartWith("Quaker Porridge oats").And.Contain("40 g").And.EndWith("149"));
        });
    }

    [Test]
    public void AnEntryAddedByServings_ShowsTheServingAndTheFoodsLabel()
    {
        var cut = RenderOpen(DashboardSamples.Loaded);

        Assert.That(Text(cut, "entry-2"), Does.Contain("1 serving · ½ pizza (201.8 g)"));
    }

    [TestCase(null, "1 serving · 40 g")]
    [TestCase("  ", "1 serving · 40 g")]
    public void AServingWithoutALabel_FallsBackToTheAmount(string? label, string expected)
    {
        var entry = new Core.Summary.SummaryEntry(9, 9, "Oats", null, FoodUnit.Gram, 40, 1, new(149, 4.4, 24, 3.4), label);
        var meals = Enum.GetValues<Meal>().Select(m => new Core.Summary.MealSummary(m, m == Meal.Breakfast ? entry.Nutrition : Core.Summary.Nutrition.Zero, m == Meal.Breakfast ? [entry] : [])).ToList();
        var day = DashboardSamples.Loaded with { Meals = meals };

        var cut = RenderOpen(day);

        Assert.That(Text(cut, "entry-9"), Does.Contain(expected));
    }

    [TestCase(null, "Weetabix", "Weetabix Original", "40 g")]
    [TestCase(null, "Ferrero, Nutella", "Nutella", "Ferrero · 40 g")]
    [TestCase(1.0, "Ferrero, Nutella", "Nutella", "Ferrero · 1 serving · 40 g")]
    public void ABrandedEntry_ShowsTheTitleAndTheBrandLineBeforeTheAmount(double? servings, string brands, string title, string detail)
    {
        var name = title == "Nutella" ? "Nutella" : "Original";
        var entry = new Core.Summary.SummaryEntry(9, 9, name, brands.Split(',')[0], FoodUnit.Gram, 40, servings, new(149, 4.4, 24, 3.4), Brands: brands);
        var meals = Enum.GetValues<Meal>().Select(m => new Core.Summary.MealSummary(m, m == Meal.Breakfast ? entry.Nutrition : Core.Summary.Nutrition.Zero, m == Meal.Breakfast ? [entry] : [])).ToList();

        var cut = RenderOpen(DashboardSamples.Loaded with { Meals = meals });

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find("[data-testid=entry-9] .text").TextContent, Is.EqualTo(title));
            Assert.That(cut.Find("[data-testid=entry-9] .detail").TextContent, Is.EqualTo(detail));
        });
    }

    [Test]
    public void Entries_AreTappableRows()
    {
        var cut = RenderOpen(DashboardSamples.Loaded, p => p.Add(x => x.OnEdit, (EntryEditRequest _) => { }));

        Assert.That(cut.FindAll("button[data-testid^=entry-]"), Has.Count.EqualTo(3));
    }

    [TestCase(2, 22, Meal.Lunch)]
    [TestCase(4, 24, Meal.Snacks)]
    public async Task TappingAnEntry_RaisesItWithItsMealAndTheDay(int entryId, int foodId, Meal meal)
    {
        EntryEditRequest? request = null;
        var cut = RenderOpen(DashboardSamples.Loaded, p => p.Add(x => x.OnEdit, (EntryEditRequest r) => request = r), Today.AddDays(2));

        await cut.Find($"[data-testid=entry-{entryId}]").ClickAsync();

        Assert.Multiple(() =>
        {
            Assert.That((request!.Entry.EntryId, request.Entry.FoodId), Is.EqualTo((entryId, foodId)));
            Assert.That((request.Meal, request.Date), Is.EqualTo((meal, Today.AddDays(2))));
        });
    }

    [Test]
    public async Task NoTarget_ShowsCaloriesEatenAndAWayToSetOne()
    {
        var settings = 0;
        var cut = Render(DashboardSamples.NoTarget, p => p.Add(x => x.OnSettings, () => settings++));

        await cut.Find("[data-testid=dashboard-set-target]").ClickAsync();

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-ring-value"), Is.EqualTo("762"));
            Assert.That(Text(cut, "dashboard-ring-caption"), Is.EqualTo("kcal eaten"));
            Assert.That(Text(cut, "dashboard-no-target"), Is.EqualTo("No target set"));
            Assert.That(Exists(cut, "dashboard-target"), Is.False);
            Assert.That(settings, Is.EqualTo(1));
        });
    }

    [Test]
    public void TheMacros_AreTheKitsStackedBarInDataSeriesOneTwoAndThree()
    {
        var cut = Render(DashboardSamples.Loaded);

        var share = cut.Find("[data-testid=dashboard-share]");
        Assert.Multiple(() =>
        {
            Assert.That(share.GetAttribute("aria-label"), Does.StartWith("Energy share: Protein ").And.Contain("Carbs ").And.Contain("Fat "));
            Assert.That(Text(cut, "dashboard-share-label-0"), Does.StartWith("Protein ").And.EndWith(" g"));
            Assert.That(Text(cut, "dashboard-share-label-1"), Does.StartWith("Carbs ").And.EndWith(" g"));
            Assert.That(Text(cut, "dashboard-share-label-2"), Does.StartWith("Fat ").And.EndWith(" g"));
            Assert.That(cut.Find("[data-testid=dashboard-share-segment-0]").ClassList, Does.Contain("series-1"));
            Assert.That(cut.Find("[data-testid=dashboard-share-segment-1]").ClassList, Does.Contain("series-2"));
            Assert.That(cut.Find("[data-testid=dashboard-share-segment-2]").ClassList, Does.Contain("series-3"));
        });
    }

    private static Core.Summary.DaySummary WithTotals(Core.Summary.Nutrition totals, int? target) =>
        DashboardSamples.Loaded with { Totals = totals, TargetKcal = target };

    [Test]
    public void TheMacroLabels_AreInGrams_AndTheBarIsSizedByKcal()
    {
        var cut = Render(WithTotals(new Core.Summary.Nutrition(500, 30, 67, 29), 2100));

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-share-label-0"), Is.EqualTo("Protein 30 g"));
            Assert.That(Text(cut, "dashboard-share-label-1"), Is.EqualTo("Carbs 67 g"));
            Assert.That(Text(cut, "dashboard-share-label-2"), Is.EqualTo("Fat 29 g"));
            Assert.That(cut.Find("[data-testid=dashboard-share]").GetAttribute("aria-label"), Does.Contain("Protein 30 g, 19%").And.Contain("Carbs 67 g, 41%").And.Contain("Fat 29 g, 40%"), "the screen-reader text follows the grams while the shares are kcal");
        });
    }

    [Test]
    public void TheMacroLabels_RoundGramsToOneDecimal_AndCountNegativeGramsAsZero()
    {
        var cut = Render(WithTotals(new Core.Summary.Nutrition(500, 30.375, -5, 10), 2100));

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-share-label-0"), Is.EqualTo("Protein 30.4 g"));
            Assert.That(Text(cut, "dashboard-share-label-1"), Is.EqualTo("Carbs 0 g"));
            Assert.That(Text(cut, "dashboard-share-label-2"), Is.EqualTo("Fat 10 g"));
            Assert.That(cut.Find("[data-testid=dashboard-share-segment-0]").GetAttribute("style"), Does.Contain("57.547"), "30.375 g is 121.5 kcal, rounded half up to 122 of 212 kcal");
        });
    }

    [Test]
    public void EatingExactlyTheTarget_ShowsZeroLeft_NotOver()
    {
        var cut = Render(WithTotals(new Core.Summary.Nutrition(2100, 30, 67, 29), 2100));

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-ring-value"), Is.EqualTo("0"));
            Assert.That(Text(cut, "dashboard-ring-caption"), Is.EqualTo("kcal left"));
            Assert.That(cut.Find("[data-testid=dashboard-ring]").ClassList, Does.Not.Contain("over"));
        });
    }

    [Test]
    public void ATargetOfZero_IsNoTarget()
    {
        var cut = Render(WithTotals(new Core.Summary.Nutrition(762, 30, 67, 29), 0));

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-ring-caption"), Is.EqualTo("kcal eaten"));
            Assert.That(cut.Find("[data-testid=dashboard-ring]").GetAttribute("aria-label"), Is.EqualTo("762 kcal eaten. No target set."));
        });
    }

    [Test]
    public void ANegativeTotal_ShowsAsZeroEaten()
    {
        var cut = Render(WithTotals(new Core.Summary.Nutrition(-50, 30, 67, 29), 2100));

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-eaten"), Is.EqualTo("0"));
            Assert.That(Text(cut, "dashboard-ring-value"), Is.EqualTo("2,100"));
            Assert.That(cut.Find("[data-testid=dashboard-ring]").GetAttribute("aria-label"), Is.EqualTo("2,100 kcal left. Eaten 0 of 2,100 kcal target."));
        });
    }

    [TestCase(99, "99")]
    [TestCase(9999, "9,999")]
    [TestCase(12345, "12,345")]
    [TestCase(123456, "123,456")]
    [TestCase(1234567, "1,234,567")]
    public void TheRingFigure_IsTheKitsFigureWithTheNumberAsText(int eaten, string shown)
    {
        var cut = Render(WithTotals(new Core.Summary.Nutrition(eaten, 30, 67, 29), null));

        var value = cut.Find("[data-testid=dashboard-ring-value]");
        Assert.Multiple(() =>
        {
            Assert.That(value.TextContent.Trim(), Is.EqualTo(shown));
            Assert.That(value.ClassList, Does.Contain("value"), "the kit's figure, not app markup");
            Assert.That(Text(cut, "dashboard-ring-caption"), Is.EqualTo("kcal eaten"));
            Assert.That(cut.Find("[data-testid=dashboard-ring]").GetAttribute("aria-label"), Is.EqualTo($"{shown} kcal eaten. No target set."));
        });
    }

    [Test]
    public void TheRingStyling_BelongsToTheKit_NoRingNumberInAppCss()
    {
        var files = RepoFiles.Find("*.css", "src", "CalorieTracker.UI").Concat(RepoFiles.Find("*.razor", "src", "CalorieTracker.UI"));

        Assert.That(files.Where(f => File.ReadAllText(f).Contains("ring-number", StringComparison.Ordinal)), Is.Empty);
    }

    [Test]
    public void TheRing_IsTheKitsProgressRingFilledByTheCaloriesEatenOfTheTarget()
    {
        var cut = Render(DashboardSamples.Loaded);

        var ring = cut.Find("[data-testid=dashboard-ring]");
        Assert.Multiple(() =>
        {
            Assert.That(ring.GetAttribute("style"), Does.Contain("--fill: 0.3629"), "762 of 2,100");
            Assert.That(ring.GetAttribute("aria-label"), Is.EqualTo("1,338 kcal left. Eaten 762 of 2,100 kcal target."));
            Assert.That(ring.ClassList, Does.Not.Contain("over"));
        });
    }

    [Test]
    public void WithNoTarget_TheRingIsFullOnceSomethingIsEaten_AndSaysSo()
    {
        var cut = Render(DashboardSamples.NoTarget);

        var ring = cut.Find("[data-testid=dashboard-ring]");
        Assert.Multiple(() =>
        {
            Assert.That(ring.GetAttribute("style"), Does.Contain("--fill: 1"));
            Assert.That(ring.GetAttribute("aria-label"), Is.EqualTo("762 kcal eaten. No target set."));
        });
    }

    [Test]
    public void OverTarget_ShowsHowManyOver()
    {
        var cut = Render(DashboardSamples.OverTarget);

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-ring-value"), Is.EqualTo("233"));
            Assert.That(Text(cut, "dashboard-ring-caption"), Is.EqualTo("kcal over"));
            Assert.That(cut.Find("[data-testid=dashboard-ring]").ClassList, Does.Contain("over"));
            Assert.That(cut.Find("[data-testid=dashboard-ring]").GetAttribute("aria-label"), Is.EqualTo("233 kcal over. Eaten 1,233 of 1,000 kcal target."));
        });
    }

    [Test]
    public void AnEmptyDayThatIsNotToday_DoesNotSayToday()
    {
        var cut = Render(DashboardSamples.FirstRun, date: Today.AddDays(-1));

        Assert.That(Text(cut, "dashboard-empty-message"), Is.EqualTo("Nothing logged this day"));
    }

    [Test]
    public void AFutureDay_LooksLikeAnyOtherDay()
    {
        var cut = Render(DashboardSamples.Loaded, date: Today.AddDays(1));

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "date-strip-label"), Does.StartWith("Tomorrow"));
            Assert.That(Text(cut, "dashboard-ring-value"), Is.EqualTo("1,338"));
        });
    }

    [Test]
    public void Loading_ShowsASpinnerAndTheDateStripButNoDay()
    {
        var cut = Render(null, p => p.Add(x => x.Loading, true));

        Assert.Multiple(() =>
        {
            Assert.That(Exists(cut, "dashboard-loading"), Is.True);
            Assert.That(Exists(cut, "date-strip"), Is.True);
            Assert.That(Exists(cut, "dashboard-card"), Is.False);
        });
    }

    [Test]
    public async Task LoadFailed_ShowsTheErrorAndTryAgain()
    {
        var retried = 0;
        var cut = Render(null, p => p.Add(x => x.LoadFailed, true).Add(x => x.OnRetry, () => retried++));

        await cut.Find("[data-testid=dashboard-load-failed-retry]").ClickAsync();

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "dashboard-load-failed-error"), Is.EqualTo("Couldn't load this day"));
            Assert.That(retried, Is.EqualTo(1));
        });
    }

    [TestCase("breakfast", "Breakfast")]
    [TestCase("lunch", "Lunch")]
    [TestCase("dinner", "Dinner")]
    [TestCase("snacks", "Snacks")]
    public void MealPlus_IsNamedForItsMeal_IsTheFilledStyleAndShowsAPlus(string id, string meal)
    {
        var cut = Render(DashboardSamples.Loaded);

        var add = cut.Find($"[data-testid=meal-{id}-add]");

        Assert.Multiple(() =>
        {
            Assert.That(add.GetAttribute("aria-label"), Is.EqualTo($"Add to {meal}"));
            Assert.That(add.ClassList, Does.Contain("filled"));
            Assert.That(add.QuerySelector("svg path")!.GetAttribute("d"), Is.EqualTo(Context.Render<Icon>(p => p.Add(x => x.Name, IconName.Plus)).Find("path").GetAttribute("d")));
        });
    }

    [Test]
    public void TheOpenMealsToggle_ControlsTheEntriesItShows()
    {
        var cut = RenderOpen(DashboardSamples.FullDay);

        var toggle = cut.Find("[data-testid=meal-lunch-toggle]");

        Assert.Multiple(() =>
        {
            Assert.That(toggle.GetAttribute("aria-expanded"), Is.EqualTo("true"));
            Assert.That(toggle.GetAttribute("aria-controls"), Is.EqualTo("meal-lunch-entries"));
            Assert.That(cut.Find("#meal-lunch-entries").QuerySelectorAll("li"), Is.Not.Empty);
        });
    }

    [Test]
    public async Task MealPlus_RaisesTheMealAndTheDayOnTheStrip()
    {
        var requests = new List<MealAddRequest>();
        var cut = Render(DashboardSamples.Loaded, p => p.Add(x => x.OnAdd, requests.Add), Today.AddDays(2));

        await cut.Find("[data-testid=meal-dinner-add]").ClickAsync();

        Assert.That(requests, Is.EqualTo(new[] { new MealAddRequest(Meal.Dinner, Today.AddDays(2)) }));
    }

    [Test]
    public async Task DateStrip_RaisesPreviousNextAndToday()
    {
        var raised = new List<string>();
        var cut = Render(DashboardSamples.Loaded, p => p
            .Add(x => x.OnPrevious, () => raised.Add("previous"))
            .Add(x => x.OnNext, () => raised.Add("next"))
            .Add(x => x.OnToday, () => raised.Add("today")));

        await cut.Find("[data-testid=date-strip-previous]").ClickAsync();
        await cut.Find("[data-testid=date-strip-next]").ClickAsync();
        await cut.Find("[data-testid=date-strip-label]").ClickAsync();

        Assert.That(raised, Is.EqualTo(new[] { "previous", "next", "today" }));
    }

    [Test]
    public void NavigationBar_ShowsTodayAsCurrentWithNoBackArrow()
    {
        var cut = Render(DashboardSamples.Loaded);

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find("[aria-current=page]").GetAttribute("data-testid"), Is.EqualTo("today-link"));
            Assert.That(cut.FindAll("[data-testid=back]"), Is.Empty);
        });
    }

    private BunitJSModuleInterop? sheetModule;

    private void UseSheetModule()
    {
        sheetModule = Context.JSInterop.SetupModule("./_content/Shields.UI/Components/Overlays/Sheet.razor.js");
        sheetModule.Mode = JSRuntimeMode.Loose;
    }

    private IRenderedComponent<DashboardView> OpenSheetAt(int hour, DateOnly? date = null, Action<ComponentParameterCollectionBuilder<DashboardView>>? more = null)
    {
        UseSheetModule();
        ((FakeTimeProvider)Context.Services.GetRequiredService<TimeProvider>()).SetUtcNow(new DateTimeOffset(2026, 11, 18, hour, 0, 0, TimeSpan.Zero));
        var cut = Render(DashboardSamples.Loaded, more, date);
        cut.Find("[data-testid=add-button]").Click();
        return cut;
    }

    [Test]
    public void TheSheet_IsClosedUntilAddIsTapped()
    {
        UseSheetModule();
        var cut = Render(DashboardSamples.Loaded);
        Assert.That(Exists(cut, "add-sheet"), Is.False);

        cut.Find("[data-testid=add-button]").Click();

        Assert.That(Exists(cut, "add-sheet"), Is.True);
    }

    [TestCase(8, "breakfast")]
    [TestCase(18, "dinner")]
    public void Add_SelectsTheMealOfTheTime(int hour, string meal)
    {
        var cut = OpenSheetAt(hour);

        Assert.That(cut.Find($"[data-testid=add-sheet-meal-{meal}]").HasAttribute("checked"), Is.True);
    }

    [Test]
    public void SearchFoods_RaisesTheChosenMealAndTheDayOnTheStrip_AndClosesTheSheet()
    {
        var requests = new List<MealAddRequest>();
        var day = new DateOnly(2026, 11, 12);
        var cut = OpenSheetAt(8, day, p => p.Add(x => x.OnAdd, requests.Add));

        cut.Find("[data-testid=add-sheet-meal-lunch]").Change(true);
        cut.Find("[data-testid=add-sheet-search]").Click();

        Assert.Multiple(() =>
        {
            Assert.That(requests, Is.EqualTo(new[] { new MealAddRequest(Meal.Lunch, day) }));
            Assert.That(Exists(cut, "add-sheet"), Is.False);
        });
    }

    [Test]
    public void ScanBarcode_RaisesTheChosenMealAndTheDayOnTheStrip()
    {
        var requests = new List<MealAddRequest>();
        var day = new DateOnly(2026, 11, 12);
        var cut = OpenSheetAt(18, day, p => p.Add(x => x.OnScan, requests.Add));

        cut.Find("[data-testid=add-sheet-scan]").Click();

        Assert.That(requests, Is.EqualTo(new[] { new MealAddRequest(Meal.Dinner, day) }));
    }

    [Test]
    public async Task ScrimEscapeAndBack_CloseTheSheetWithoutNavigating_AndFocusGoesBackToAdd()
    {
        var requests = new List<MealAddRequest>();
        var cut = OpenSheetAt(12, null, p => p.Add(x => x.OnAdd, requests.Add).Add(x => x.OnScan, requests.Add));

        cut.Find("[data-testid=add-sheet-scrim]").Click();
        Assert.That(Exists(cut, "add-sheet"), Is.False, "scrim");

        cut.Find("[data-testid=add-button]").Click();
        cut.Find("[data-testid=add-sheet]").KeyDown(new KeyboardEventArgs { Key = "Escape" });
        Assert.That(Exists(cut, "add-sheet"), Is.False, "Escape");

        cut.Find("[data-testid=add-button]").Click();
        await BackButton.HandleAsync();
        cut.WaitForAssertion(() => Assert.That(Exists(cut, "add-sheet"), Is.False), TimeSpan.FromSeconds(2));

        Assert.Multiple(() =>
        {
            Assert.That(requests, Is.Empty);
            Assert.That(sheetModule!.Invocations["close"], Has.Count.EqualTo(3), "focus is released to Add each time");
        });
    }

    private static readonly IReadOnlyList<UsualFoodRow> UsualRows = [new(7, "Pasta", "150 g · 222 kcal")];

    [TestCase(true, false)]
    [TestCase(false, true)]
    public void UsualPlus_AsksForTheDayOnTheStrip_AndClosesTheSheetOnlyWhenAdded(bool added, bool stillOpen)
    {
        var asked = new List<(UsualAddRequest Request, DateOnly Day)>();
        var cut = OpenSheetAt(19, Today.AddDays(-2), p => p
            .Add(x => x.UsualFoods, UsualRows)
            .Add(x => x.OnAddUsual, (request, day) =>
            {
                asked.Add((request, day));
                return Task.FromResult(added);
            }));

        cut.Find("[data-testid=add-sheet-usual-7-add]").Click();

        Assert.Multiple(() =>
        {
            Assert.That(asked, Is.EqualTo(new[] { (new UsualAddRequest(UsualRows[0], Meal.Dinner), Today.AddDays(-2)) }));
            Assert.That(Exists(cut, "add-sheet"), Is.EqualTo(stillOpen));
        });
    }

    [Test]
    public void TheSheet_PassesTheUsualFoodsErrorAndMealChangesThrough()
    {
        var meals = new List<Meal>();
        var cut = OpenSheetAt(8, null, p => p
            .Add(x => x.UsualFoods, UsualRows)
            .Add(x => x.UsualAddError, "Couldn't add Pasta to Breakfast. Try again.")
            .Add(x => x.OnMealChanged, meals.Add));

        cut.Find("[data-testid=add-sheet-meal-lunch]").Change(true);

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "add-sheet-usual-7-title"), Is.EqualTo("Pasta"));
            Assert.That(Text(cut, "add-sheet-add-error"), Is.EqualTo("Couldn't add Pasta to Breakfast. Try again."));
            Assert.That(meals, Is.EqualTo(new[] { Meal.Breakfast, Meal.Lunch }));
        });
    }

    [Test]
    public async Task SettingsGear_RaisesOnSettings()
    {
        var settings = false;
        var cut = Render(DashboardSamples.Loaded, p => p.Add(x => x.OnSettings, () => settings = true));

        await cut.Find("[data-testid=settings]").ClickAsync();

        Assert.That(settings, Is.True);
    }

    [Test]
    public async Task NewRecipeButton_RaisesOnAddRecipe()
    {
        var added = false;
        var cut = Render(DashboardSamples.Loaded, p => p.Add(x => x.OnAddRecipe, () => added = true));

        await cut.Find("[data-testid=new-recipe]").ClickAsync();

        Assert.That(added, Is.True);
    }

    [Test]
    public void ASnackbarPostedBeforeTheScreenOpens_Shows()
    {
        Context.Services.GetRequiredService<SnackbarService>().Show("Oats added to Lunch", "Undo", () => Task.CompletedTask);

        var cut = Render(DashboardSamples.Loaded);

        Assert.Multiple(() =>
        {
            Assert.That(Text(cut, "snackbar-message"), Is.EqualTo("Oats added to Lunch"));
            Assert.That(Text(cut, "snackbar-action"), Is.EqualTo("Undo"));
        });
    }

    private static readonly string[] Meals = ["breakfast", "lunch", "dinner", "snacks"];

    private static string ExpandedOf(IRenderedComponent<DashboardView> cut, string meal) => cut.Find($"[data-testid=meal-{meal}-toggle]").GetAttribute("aria-expanded")!;

    private static void Tap(IRenderedComponent<DashboardView> cut, string meal) => cut.Find($"[data-testid=meal-{meal}-toggle]").Click();

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(1)]
    public void EveryMeal_OnAnyDay_IsAToggleThatShowsItsEntriesWhenOpen(int days)
    {
        var cut = RenderOpen(DashboardSamples.FullDay, date: Today.AddDays(days));

        Assert.Multiple(() =>
        {
            foreach (var meal in Meals)
            {
                Assert.That(cut.Find($"[data-testid=meal-{meal}-toggle]").TagName, Is.EqualTo("BUTTON"), meal);
                Assert.That(ExpandedOf(cut, meal), Is.EqualTo("true"), meal);
                Assert.That(cut.FindAll($"[data-testid=meal-{meal}-section] ul .row"), Has.Count.EqualTo(1), meal);
                Assert.That(Exists(cut, $"meal-{meal}-total"), Is.True, meal);
                Assert.That(Exists(cut, $"meal-{meal}-hint"), Is.False, meal);
            }
        });
    }

    [TestCase(-1)]
    [TestCase(1)]
    public void OnAPastOrFutureDay_EveryMealStartsFolded_WithItsSummary(int days)
    {
        var cut = Render(DashboardSamples.FullDay, date: Today.AddDays(days));

        Assert.Multiple(() =>
        {
            foreach (var meal in Meals)
            {
                Assert.That(ExpandedOf(cut, meal), Is.EqualTo("false"), meal);
                Assert.That(cut.FindAll($"[data-testid=meal-{meal}-section] ul"), Is.Empty, meal);
                Assert.That(Exists(cut, $"meal-{meal}-hint"), Is.True, meal);
            }
        });
    }

    [Test]
    public void OnToday_EveryMealStartsFolded_WithItsSummary()
    {
        var cut = Render(DashboardSamples.FullDay);

        Assert.Multiple(() =>
        {
            foreach (var meal in Meals)
            {
                Assert.That(ExpandedOf(cut, meal), Is.EqualTo("false"), meal);
                Assert.That(cut.FindAll($"[data-testid=meal-{meal}-section] ul"), Is.Empty, meal);
                Assert.That(Exists(cut, $"meal-{meal}-hint"), Is.True, meal);
            }
        });
    }

    [TestCase("breakfast", "1 item · 149 kcal", 0)]
    [TestCase("lunch", "1 item · 521 kcal", 0)]
    [TestCase("dinner", "1 item · 125 kcal", 0)]
    [TestCase("snacks", "1 item · 92 kcal", 0)]
    [TestCase("dinner", "1 item · 125 kcal", -1)]
    [TestCase("snacks", "1 item · 92 kcal", 1)]
    public void TappingAMeal_FoldsItToItsSummary_AndTappingAgainOpensIt(string meal, string summary, int days)
    {
        var cut = RenderOpen(DashboardSamples.FullDay, date: Today.AddDays(days));

        Tap(cut, meal);

        Assert.Multiple(() =>
        {
            Assert.That(ExpandedOf(cut, meal), Is.EqualTo("false"));
            Assert.That(Text(cut, $"meal-{meal}-hint"), Is.EqualTo(summary));
            Assert.That(Exists(cut, $"meal-{meal}-total"), Is.False, "the folded line is the hint, so the total is not shown twice");
            Assert.That(cut.FindAll($"[data-testid=meal-{meal}-section] ul"), Is.Empty);
            Assert.That(Exists(cut, $"meal-{meal}-add"), Is.True, "the + stays");
            Assert.That(Meals.Where(m => m != meal).Select(m => ExpandedOf(cut, m)), Is.All.EqualTo("true"), "only the tapped meal folds");
        });

        Tap(cut, meal);

        Assert.Multiple(() =>
        {
            Assert.That(ExpandedOf(cut, meal), Is.EqualTo("true"));
            Assert.That(cut.FindAll($"[data-testid=meal-{meal}-section] ul .row"), Has.Count.EqualTo(1));
            Assert.That(Exists(cut, $"meal-{meal}-hint"), Is.False);
        });
    }

    [Test]
    public void AFoldedMealWithSeveralEntries_SaysItems()
    {
        var cut = RenderOpen(DashboardSamples.OverTarget);

        Tap(cut, "lunch");

        Assert.That(Text(cut, "meal-lunch-hint"), Is.EqualTo("2 items · 646 kcal"));
    }

    [Test]
    public void AnEmptyMeal_FoldsToNothingLogged_AndOpensToNothingLogged()
    {
        var cut = RenderOpen(DashboardSamples.Loaded);

        Tap(cut, "dinner");

        Assert.That(Text(cut, "meal-dinner-hint"), Is.EqualTo("Nothing logged"));

        Tap(cut, "dinner");

        Assert.Multiple(() =>
        {
            Assert.That(ExpandedOf(cut, "dinner"), Is.EqualTo("true"));
            Assert.That(Text(cut, "meal-dinner-none"), Is.EqualTo("Nothing logged"));
            Assert.That(Exists(cut, "meal-dinner-total"), Is.False);
        });
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(1)]
    public void AnOpenEmptyMeal_SaysNothingLogged_OnAnyDay_WithOrWithoutOtherEntries(int days)
    {
        var withOthers = RenderOpen(DashboardSamples.Loaded, date: Today.AddDays(days));
        var emptyDay = RenderOpen(DashboardSamples.FirstRun, date: Today.AddDays(days));

        Assert.Multiple(() =>
        {
            Assert.That(Text(withOthers, "meal-dinner-none"), Is.EqualTo("Nothing logged"));
            foreach (var meal in Meals)
            {
                Assert.That(ExpandedOf(emptyDay, meal), Is.EqualTo("true"), meal);
                Assert.That(Text(emptyDay, $"meal-{meal}-none"), Is.EqualTo("Nothing logged"), meal);
                Assert.That(Exists(emptyDay, $"meal-{meal}-total"), Is.False, meal);
            }
        });
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(1)]
    public void NoMeal_ShowsANowChipOrAStartTime(int days)
    {
        foreach (var summary in new[] { DashboardSamples.FirstRun, DashboardSamples.Loaded, DashboardSamples.FullDay })
        {
            var cut = Render(summary, date: Today.AddDays(days));
            Assert.That(cut.FindAll("[data-testid$=-badge]"), Is.Empty, "open");
            foreach (var meal in Meals)
            {
                Tap(cut, meal);
            }

            Assert.Multiple(() =>
            {
                Assert.That(cut.FindAll("[data-testid$=-badge]"), Is.Empty, "folded");
                Assert.That(cut.FindAll("[data-testid$=-hint]").Select(e => e.TextContent.Trim()), Has.None.StartsWith("from "));
                Assert.That(cut.Markup, Does.Not.Contain(">Now<"));
            });
        }
    }

    [Test]
    public void TheMealHeader_HasAnUpArrowWhenOpenAndADownArrowWhenFolded()
    {
        var cut = RenderOpen(DashboardSamples.FullDay);
        string PathOf(IconName name) => Context.Render<Icon>(p => p.Add(x => x.Name, name)).Find("path").GetAttribute("d")!;
        string Shown() => cut.Find("[data-testid=meal-dinner-toggle] svg path").GetAttribute("d")!;

        Assert.That(Shown(), Is.EqualTo(PathOf(IconName.Up)), "open shows the up arrow");

        Tap(cut, "dinner");

        Assert.That(Shown(), Is.EqualTo(PathOf(IconName.Down)), "folded shows the down arrow");
    }

    [Test]
    public void FoldedMeals_ResetToTheDefaultsWhenTheDayChanges()
    {
        var cut = Render(DashboardSamples.FullDay);
        Tap(cut, "lunch");
        Tap(cut, "snacks");

        cut.Render(p => p.Add(x => x.Date, Today.AddDays(-1)));

        Assert.That(Meals.Select(m => ExpandedOf(cut, m)), Is.All.EqualTo("false"), "on the other day every meal starts folded");

        Tap(cut, "dinner");
        cut.Render(p => p.Add(x => x.Date, Today));

        Assert.That(Meals.Select(m => ExpandedOf(cut, m)), Is.EqualTo(new[] { "false", "false", "false", "false" }), "back on today every meal starts folded again");
    }

    [Test]
    public void FoldedMeal_ShowsThatMealFolded()
    {
        var cut = Render(DashboardSamples.Loaded, p => p.Add(x => x.FoldedMeal, Meal.Lunch));

        Assert.Multiple(() =>
        {
            Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("false"));
            Assert.That(Text(cut, "meal-lunch-hint"), Is.EqualTo("1 item · 521 kcal"));
        });
    }

    [Test]
    public void ANewFoldedMeal_ReleasesTheEarlierOne()
    {
        var cut = Render(DashboardSamples.FullDay, p => p.Add(x => x.FoldedMeal, Meal.Lunch));
        Tap(cut, "lunch");

        Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("true"), "the tap opens the story-folded meal");

        cut.Render(p => p.Add(x => x.FoldedMeal, Meal.Dinner));

        Assert.Multiple(() =>
        {
            Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("false"), "the new story fold releases the earlier one back to the folded default");
            Assert.That(ExpandedOf(cut, "dinner"), Is.EqualTo("false"));
        });
    }

    [Test]
    public void OpenMeal_ShowsThatMealOpen_EverythingElseStaysFold()
    {
        var cut = Render(DashboardSamples.Loaded, p => p.Add(x => x.OpenMeal, Meal.Lunch));

        Assert.Multiple(() =>
        {
            Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("true"));
            Assert.That(Meals.Where(m => m != "lunch").Select(m => ExpandedOf(cut, m)), Is.All.EqualTo("false"));
        });
    }

    [Test]
    public void OpenMeal_AppliedWhenTheValueChanges_AndReleasesTheEarlierOne()
    {
        var cut = Render(DashboardSamples.Loaded);

        cut.Render(p => p.Add(x => x.OpenMeal, Meal.Lunch));

        Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("true"), "the opened meal opens");

        cut.Render(p => p.Add(x => x.OpenMeal, Meal.Dinner));

        Assert.Multiple(() =>
        {
            Assert.That(ExpandedOf(cut, "dinner"), Is.EqualTo("true"));
            Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("false"), "the new open meal releases the earlier one back to the folded default");
        });
    }

    [Test]
    public void OpenMeal_ForgottenWhenTheDayChanges()
    {
        var cut = Render(DashboardSamples.Loaded, p => p.Add(x => x.OpenMeal, Meal.Lunch));

        cut.Render(p => p.Add(x => x.Date, Today.AddDays(-1)));

        Assert.That(Meals.Select(m => ExpandedOf(cut, m)), Is.All.EqualTo("false"), "on the other day every meal starts folded");

        cut.Render(p => p.Add(x => x.Date, Today));

        Assert.That(Meals.Select(m => ExpandedOf(cut, m)), Is.All.EqualTo("false"), "back on today the forgotten opened meal stays folded");
    }

    [Test]
    public void OpenMeal_AManualTapAfterwardsStillTogglesIt()
    {
        var cut = Render(DashboardSamples.Loaded, p => p.Add(x => x.OpenMeal, Meal.Lunch));

        Tap(cut, "lunch");

        Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("false"), "a tap after the parameter opened the meal folds it again");
    }

    [Test]
    public void TheMealHeader_IsAButtonAndThePlusIsAnotherButton()
    {
        var cut = Render(DashboardSamples.FullDay);

        var toggle = cut.Find("[data-testid=meal-lunch-toggle]");
        var add = cut.Find("[data-testid=meal-lunch-add]");

        Assert.Multiple(() =>
        {
            Assert.That(toggle.TagName, Is.EqualTo("BUTTON"));
            Assert.That(add.TagName, Is.EqualTo("BUTTON"));
            Assert.That(toggle.Contains(add), Is.False);
            Assert.That(toggle.ParentElement!.TagName, Is.EqualTo("H2"));
        });
    }

    [Test]
    public void ThePlusOnAFoldedMeal_RaisesOnAddForThatMeal_WithoutOpeningIt()
    {
        MealAddRequest? request = null;
        var cut = RenderOpen(DashboardSamples.FullDay, p => p.Add(x => x.OnAdd, (MealAddRequest r) => request = r));
        Tap(cut, "lunch");

        cut.Find("[data-testid=meal-lunch-add]").Click();

        Assert.Multiple(() =>
        {
            Assert.That(request, Is.EqualTo(new MealAddRequest(Meal.Lunch, Today)));
            Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("false"));
        });
    }

    [Test]
    public void AQuickAddToAFoldedMeal_OpensItWithTheNewEntry_AndLeavesOtherFoldsAlone()
    {
        UseSheetModule();
        var asked = new List<UsualAddRequest>();
        var cut = RenderOpen(DashboardSamples.FullDay, p => p
            .Add(x => x.UsualFoods, UsualRows)
            .Add(x => x.OnAddUsual, (request, _) =>
            {
                asked.Add(request);
                return Task.FromResult(true);
            }));
        Tap(cut, "lunch");
        Tap(cut, "breakfast");
        cut.Find("[data-testid=add-button]").Click();
        cut.Find("[data-testid=add-sheet-meal-lunch]").Change(true);

        cut.Find("[data-testid=add-sheet-usual-7-add]").Click();
        cut.Render(p => p.Add(x => x.Summary, DashboardSamples.OverTarget));

        Assert.Multiple(() =>
        {
            Assert.That(asked, Is.EqualTo(new[] { new UsualAddRequest(UsualRows[0], Meal.Lunch) }));
            Assert.That(Exists(cut, "add-sheet"), Is.False);
            Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("true"));
            Assert.That(cut.FindAll("[data-testid=meal-lunch-section] ul .row"), Has.Count.EqualTo(2));
            Assert.That(ExpandedOf(cut, "breakfast"), Is.EqualTo("false"));
        });
    }

    [Test]
    public void AFailedQuickAdd_LeavesAFoldedMealFolded()
    {
        UseSheetModule();
        var cut = RenderOpen(DashboardSamples.FullDay, p => p
            .Add(x => x.UsualFoods, UsualRows)
            .Add(x => x.OnAddUsual, (_, _) => Task.FromResult(false)));
        Tap(cut, "lunch");
        cut.Find("[data-testid=add-button]").Click();
        cut.Find("[data-testid=add-sheet-meal-lunch]").Change(true);

        cut.Find("[data-testid=add-sheet-usual-7-add]").Click();

        Assert.That(ExpandedOf(cut, "lunch"), Is.EqualTo("false"));
    }

    [Test]
    public void TheCard_HoldsTheCompactRingAndTheMacros()
    {
        var cut = Render(DashboardSamples.Loaded);

        var card = cut.Find("[data-testid=dashboard-card]");

        Assert.Multiple(() =>
        {
            Assert.That(card.ClassList, Is.EqualTo(new[] { "card" }), "the kit's Card");
            Assert.That(card.QuerySelector("[data-testid=dashboard-ring]")!.ClassList, Does.Contain("compact"));
            Assert.That(card.QuerySelector("[data-testid=dashboard-share]"), Is.Not.Null);
            Assert.That(card.QuerySelector("[data-testid=dashboard-eaten]"), Is.Not.Null);
        });
    }

    [Test]
    public void OnAnEmptyDay_TheCardHasNoMacros_AndTheEmptyStateSitsUnderIt()
    {
        var cut = Render(DashboardSamples.FirstRun);

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find("[data-testid=dashboard-card]").QuerySelector("[data-testid=dashboard-share]"), Is.Null);
            Assert.That(Exists(cut, "dashboard-empty"), Is.True);
        });
    }
}
