using AngleSharp.Dom;
using CalorieTracker.Core.Data;
using CalorieTracker.Core.Foods;
using CalorieTracker.Core.Summary;
using CalorieTracker.Core.Trends;
using CalorieTracker.UI.Models.Scan;
using CalorieTracker.UI.Models.Search;
using CalorieTracker.UI.Models.Serving;
using CalorieTracker.UI.Navigation;
using CalorieTracker.UI.Screens;
using CalorieTracker.UI.Stories;
using CalorieTracker.UI.Stories.Stories.Screens;
using Microsoft.Extensions.DependencyInjection;
using Shields.UI.Components.Feedback;
using Shields.UI.Theme;

namespace CalorieTracker.UI.Tests.Stories;

/// <summary>A screen state: its stories section and story name, and how to render it.</summary>
/// <param name="Section">Stories title under the app's section, e.g. "Screens/Settings".</param>
/// <param name="Name">Story name.</param>
/// <param name="Render">Renders the state with every callback set and returns its elements.</param>
public sealed record ScreenState(string Section, string Name, Func<BunitContext, IReadOnlyList<IElement>> Render)
{
    public override string ToString() => $"{StoryTitles.Prefix}{Section}/{Name}";
}

/// <summary>Every screen state that has a story, in story order. Renders mirror the stories, with every callback set.</summary>
public static class ScreenStates
{
    private static readonly IReadOnlyList<Food> SampleFoods =
    [
        new() { Id = 1, Name = "Oats, rolled", Unit = FoodUnit.Gram, Kcal = 375, ProteinG = 11, CarbsG = 60, FatG = 9, FibreG = 8.5, SugarsG = 1, SaturatesG = 1.6, SaltG = 0 },
        new() { Id = 2, Name = "Porridge oats", Brand = "Quaker", Unit = FoodUnit.Gram, Kcal = 372, ProteinG = 11, CarbsG = 60, FatG = 8.5 },
        new() { Id = 3, Name = "Oat drink", Brand = "Oatly", Unit = FoodUnit.Millilitre, Kcal = 46, ProteinG = 1, CarbsG = 6.7, FatG = 1.5 },
    ];

    internal static readonly Food Pizza = new()
    {
        Id = 11,
        Name = "Margherita pizza",
        Brand = "Casa Roma",
        Unit = FoodUnit.Gram,
        Kcal = 258,
        ProteinG = 11.2,
        CarbsG = 31.5,
        FatG = 9.9,
    };

    internal static readonly Food Mars = new()
    {
        Id = 15,
        Name = "Mars",
        Brand = "Mars",
        Brands = "Mars, Mars Wrigley",
        PackageLabel = "51 g",
        Unit = FoodUnit.Gram,
        Kcal = 449,
        ProteinG = 4,
        CarbsG = 69,
        FatG = 17,
        PackageAmount = 51,
    };

    internal static readonly Food Biscuits = new()
    {
        Id = 12,
        Name = "Digestive biscuits",
        Brand = "Morning Mill",
        Unit = FoodUnit.Gram,
        Kcal = 487,
        ProteinG = 7,
        CarbsG = 62,
        FatG = 22,
    };

    internal static readonly Food Cheddar = new()
    {
        Id = 13,
        Name = "Cheddar cheese",
        Unit = FoodUnit.Gram,
        Kcal = 416,
        ProteinG = 25.4,
        CarbsG = 0.1,
        FatG = 34.9,
    };

    internal static readonly Food Milk = new()
    {
        Id = 14,
        Name = "Semi-skimmed milk",
        Unit = FoodUnit.Millilitre,
        Kcal = 47,
        ProteinG = 3.5,
        CarbsG = 4.8,
        FatG = 1.7,
    };

    public static IReadOnlyList<ScreenState> All { get; } =
    [

        new("Screens/Dashboard", "First run", c => Dashboard(c, DashboardSamples.FirstRun)),
        new("Screens/Dashboard", "No target", c => Dashboard(c, DashboardSamples.NoTarget)),
        new("Screens/Dashboard", "Today", c => Dashboard(c, DashboardSamples.Loaded)),
        new("Screens/Dashboard", "Full day", c => Dashboard(c, DashboardSamples.FullDay)),
        new("Screens/Dashboard", "Meal folded", c => Dashboard(c, DashboardSamples.Loaded, foldedMeal: Meal.Lunch)),
        new("Screens/Dashboard", "Open after an add", c => Dashboard(c, DashboardSamples.Loaded, openMeal: Meal.Lunch)),
        new("Screens/Dashboard", "Past day", c => Dashboard(c, DashboardSamples.FullDay, DashboardSamples.Today.AddDays(-1))),
        new("Screens/Dashboard", "Empty day", c => Dashboard(c, DashboardSamples.FirstRun)),
        new("Screens/Dashboard", "Over target", c => Dashboard(c, DashboardSamples.OverTarget)),
        new("Screens/Dashboard", "Loading", c => Dashboard(c, null, loading: true)),
        new("Screens/Dashboard", "Load failed", c => Dashboard(c, null, loadFailed: true)),
        new("Screens/Dashboard", "Future day", c => Dashboard(c, DashboardSamples.Loaded, DashboardSamples.Today.AddDays(1))),
        new("Screens/Dashboard", "Branded foods", c => Dashboard(c, DashboardSamples.Branded)),
        new("Screens/Dashboard", "Entry removed", c => Dashboard(c, DashboardSamples.Loaded, snackbar: "Cheddar cheese removed")),
        new("Screens/Trends", "Week", c => Trends(c, TrendsPeriod.Week, new(2026, 11, 9), TrendsSamples.Week)),
        new("Screens/Trends", "Month", c => Trends(c, TrendsPeriod.Month, new(2026, 11, 1), TrendsSamples.Month)),
        new("Screens/Trends", "Year", c => Trends(c, TrendsPeriod.Year, new(2026, 1, 1), TrendsSamples.Year)),
        new("Screens/Trends", "Loading", c => Trends(c, TrendsPeriod.Week, new(2026, 11, 9), null, loading: true)),
        new("Screens/Trends", "Failed", c => Trends(c, TrendsPeriod.Week, new(2026, 11, 9), null, loadFailed: true)),
        new("Screens/Trends", "No data", c => Trends(c, TrendsPeriod.Week, new(2026, 11, 2), TrendsSamples.NoData)),
        new("Screens/Trends", "Little data", c => Trends(c, TrendsPeriod.Week, new(2026, 11, 16), TrendsSamples.LittleData)),

        new("Screens/Settings", "Default", c => Settings(c, version: "1.0.0", target: 2100)),
        new("Screens/Settings", "Dark chosen", c => Settings(c, version: "1.0.0", theme: ThemePreference.Dark, target: 2100)),
        new("Screens/Settings", "No version", c => Settings(c)),
        new("Screens/Settings", "Target set", c => Settings(c, version: "1.0.0", target: 2100)),
        new("Screens/Settings", "Target not set", c => Settings(c, version: "1.0.0")),
        new("Screens/Settings", "Invalid target", c => Settings(c, version: "1.0.0", target: 0, targetInvalidMessage: "Enter a whole number above 0, or clear the field.")),

        new("Screens/FoodSearch", "Loading", c => FoodSearch(c, query: "oat", loading: true)),
        new("Screens/FoodSearch", "Nothing typed", c => FoodSearch(c)),
        new("Screens/FoodSearch", "Nothing typed with history", c => FoodSearch(c, groups: FoodSearchSamples.IdleRecent)),
        new("Screens/FoodSearch", "Nothing typed with favourites", c => FoodSearch(c, groups: FoodSearchSamples.IdleWithFavourites)),
        new("Screens/FoodSearch", "Your recipes", c => FoodSearch(c, groups: FoodSearchSamples.IdleWithRecipes)),
        new("Screens/FoodSearch", "Pick mode", c => FoodSearch(c, groups: FoodSearchSamples.IdleWithRecipes, pick: true)),
        new("Screens/FoodSearch", "Nothing typed with favourites and more to show", c => FoodSearch(c, groups: FoodSearchSamples.IdleWithManyFavourites)),
        new("Screens/FoodSearch", "Add to a meal with favourites", c => FoodSearch(c, groups: FoodSearchSamples.IdleWithManyFavourites, meal: Meal.Breakfast)),
        new("Screens/FoodSearch", "Favourites expanded", c => FoodSearch(c, groups: FoodSearchSamples.IdleWithManyFavourites, meal: Meal.Breakfast, expanded: [FoodGroupKind.Favourites])),
        new("Screens/FoodSearch", "Results with favourites", c => FoodSearch(c, query: "milk", groups: FoodSearchSamples.MilkWithFavourites)),
        new("Screens/FoodSearch", "Favourites with an empty diary", c => FoodSearch(c, groups: FoodSearchSamples.OnlyFavourites, meal: Meal.Lunch)),
        new("Screens/FoodSearch", "Results", c => FoodSearch(c, query: "oat", groups: FoodSearchSamples.AllGroups)),
        new("Screens/FoodSearch", "Results with branded foods", c => FoodSearch(c, query: "mars", groups: FoodSearchSamples.BrandedGroup)),
        new("Screens/FoodSearch", "Results in one group", c => FoodSearch(c, query: "rolled", groups: FoodSearchSamples.OneGroup)),
        new("Screens/FoodSearch", "Results with more to show", c => FoodSearch(c, query: "oat", groups: FoodSearchSamples.LongGroup)),
        new("Screens/FoodSearch", "Results with an expanded group", c => FoodSearch(c, query: "oat", groups: FoodSearchSamples.LongGroup, expanded: [FoodGroupKind.Common])),
        new("Screens/FoodSearch", "No results", c => FoodSearch(c, query: "zzz")),
        new("Screens/FoodSearch", "Pinned search online with the notice", c => FoodSearch(c, query: "cola", groups: FoodSearchSamples.ColaStored, noticeVisible: true)),
        new("Screens/FoodSearch", "Pinned search online", c => FoodSearch(c, query: "cola", groups: FoodSearchSamples.ColaStored)),
        new("Screens/FoodSearch", "Pinned search online over many results", c => FoodSearch(c, query: "oat", groups: FoodSearchSamples.LongGroup, expanded: [FoodGroupKind.Common])),
        new("Screens/FoodSearch", "No results with pinned search online", c => FoodSearch(c, query: "zzz", noticeVisible: true)),
        new("Screens/FoodSearch", "Online searching", c => FoodSearch(c, query: "cola", groups: FoodSearchSamples.ColaStored, online: OnlineSearchState.Searching)),
        new("Screens/FoodSearch", "Online results", c => FoodSearch(c, query: "coca-cola", groups: FoodSearchSamples.ColaStored, online: OnlineSearchState.Results, products: FoodSearchSamples.OnlineColas, country: "United Kingdom")),
        new("Screens/FoodSearch", "Online results expanded", c => FoodSearch(c, query: "coca-cola", groups: FoodSearchSamples.ColaStored, online: OnlineSearchState.Results, products: FoodSearchSamples.OnlineColas, country: "United Kingdom", onlineExpanded: true)),
        new("Screens/FoodSearch", "Online results worldwide", c => FoodSearch(c, query: "coca-cola", online: OnlineSearchState.Results, products: FoodSearchSamples.OnlineFew)),
        new("Screens/FoodSearch", "Online fetching a product", c => FoodSearch(c, query: "coca-cola", online: OnlineSearchState.Importing, products: FoodSearchSamples.OnlineFew, country: "United Kingdom")),
        new("Screens/FoodSearch", "Online nothing found", c => FoodSearch(c, query: "zzz", online: OnlineSearchState.None)),
        new("Screens/FoodSearch", "Online busy", c => FoodSearch(c, query: "cola", groups: FoodSearchSamples.ColaStored, online: OnlineSearchState.Busy)),
        new("Screens/FoodSearch", "Online offline", c => FoodSearch(c, query: "cola", groups: FoodSearchSamples.ColaStored, online: OnlineSearchState.Offline)),
        new("Screens/FoodSearch", "Online failed", c => FoodSearch(c, query: "cola", groups: FoodSearchSamples.ColaStored, online: OnlineSearchState.Failed)),
        new("Screens/FoodSearch", "Online product unavailable", c => FoodSearch(c, query: "coca-cola", groups: FoodSearchSamples.ColaStored, online: OnlineSearchState.Unavailable, products: FoodSearchSamples.OnlineFew, country: "United Kingdom")),
        new("Screens/FoodSearch", "Search failed", c => FoodSearch(c, query: "oat", failed: true)),
        new("Screens/Scan", "Opening camera", c => Scan(c, ScanState.OpeningCamera)),
        new("Screens/Scan", "Closing camera", c => Scan(c, ScanState.Closing)),
        new("Screens/Scan", "Looking up", c => Scan(c, ScanState.LookingUp)),
        new("Screens/Scan", "Adding to another day", c => Scan(c, ScanState.LookingUp, Meal.Dinner, DashboardSamples.Today.AddDays(-6))),
        new("Screens/Scan", "Not found", c => Scan(c, ScanState.NotFound)),
        new("Screens/Scan", "Camera unavailable", c => Scan(c, ScanState.CameraUnavailable)),

        new("Screens/Serving", "Servings", c => Serving(c, Pizza, EntryMode.Servings, 1, 201.8, Meal.Lunch, servings: ServingSamples.PizzaServings, favourite: false)),
        new("Screens/Serving", "Grams with a serving", c => Serving(c, Pizza, EntryMode.Grams, 150, 150, Meal.Lunch, servings: ServingSamples.PizzaServings)),
        new("Screens/Serving", "Choose between two servings", c => Serving(c, ServingSamples.Cola, EntryMode.Servings, 1, 250, Meal.Snacks, servings: ServingSamples.ColaServings, servingId: 161)),
        new("Screens/Serving", "Own serving chosen", c => Serving(c, ServingSamples.Cola, EntryMode.Servings, 2, 400, Meal.Snacks, servings: ServingSamples.ColaServings, servingId: 163)),
        new("Screens/Serving", "Add your own serving", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, addingOwn: true, ownLabel: "1 slice", ownAmount: 28)),
        new("Screens/Serving", "Own serving invalid", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, addingOwn: true, ownLabel: "1 slice", ownAmount: 0)),
        new("Screens/Serving", "Own serving repeats a size", c => Serving(c, ServingSamples.Cola, EntryMode.Servings, 1, 250, Meal.Snacks, servings: ServingSamples.ColaServings, servingId: 161, addingOwn: true, ownLabel: "Big mug", ownAmount: 200, ownError: "You already have a serving of that size.")),
        new("Screens/Serving", "Scanned product with no serving", c => Serving(c, Biscuits, EntryMode.Grams, 30, 30, Meal.Lunch)),
        new("Screens/Serving", "CoFID ingredient", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch)),
        new("Screens/Serving", "Liquid", c => Serving(c, Milk, EntryMode.Grams, 250, 250, Meal.Breakfast)),
        new("Screens/Serving", "Preset meal", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Dinner)),
        new("Screens/Serving", "Suggested meal", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, suggestedAt: new TimeOnly(12, 40))),
        new("Screens/Serving", "Invalid amount", c => Serving(c, Cheddar, EntryMode.Grams, 0, 0, Meal.Lunch)),
        new("Screens/Serving", "Amount too large", c => Serving(c, Cheddar, EntryMode.Grams, 12000, 12000, Meal.Lunch)),
        new("Screens/Serving", "Saving", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, saving: true)),
        new("Screens/Serving", "Save failed", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, saveFailed: true)),
        new("Screens/Serving", "Edit entry", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, editing: true)),
        new("Screens/Serving", "Edit entry in servings", c => Serving(c, Pizza, EntryMode.Servings, 1, 201.8, Meal.Lunch, editing: true, servings: ServingSamples.PizzaServings)),
        new("Screens/Serving", "Saving entry", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, saving: true, editing: true)),
        new("Screens/Serving", "Entry save failed", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, saveFailed: true, editing: true)),
        new("Screens/Serving", "Entry remove failed", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, removeFailed: true, editing: true)),
        new("Screens/Serving", "Entry already removed", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, entryGone: true, editing: true)),
        new("Screens/Serving", "Favourite", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, favourite: true, snackbar: "Added to favourites", snackbarAction: null)),
        new("Screens/Serving", "Favourite update failed", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, favourite: false, snackbar: "Couldn't update favourites. Try again.", snackbarAction: null)),
        new("Screens/Serving", "Edit entry favourite", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, editing: true, favourite: true)),
        new("Screens/Serving", "Edit entry favourite removed", c => Serving(c, Cheddar, EntryMode.Grams, 30, 30, Meal.Lunch, editing: true, favourite: false, snackbar: "Removed from favourites")),
        new("Screens/Serving", "Loading", c => Serving(c, null, loading: true)),
        new("Screens/Serving", "Load failed", c => Serving(c, null, loadFailed: true)),
        new("Screens/Serving", "Food not found", c => Serving(c, null)),

        new("Screens/RecipeEditor", "New recipe", c => RecipeEditor(c)),
        new("Screens/RecipeEditor", "With ingredients", c => RecipeEditor(c, name: "Simple cake", ingredients: RecipeEditorSamples.Cake)),
        new("Screens/RecipeEditor", "Final weight", c => RecipeEditor(c, name: "Simple cake", ingredients: RecipeEditorSamples.Cake, finalWeight: RecipeEditorSamples.Weighed)),
        new("Screens/RecipeEditor", "Editing", c => RecipeEditor(c, name: "Simple cake", ingredients: RecipeEditorSamples.Cake, editing: true)),
        new("Screens/RecipeEditor", "Save failed", c => RecipeEditor(c, name: "Simple cake", ingredients: RecipeEditorSamples.Cake, saveFailed: true)),

    ];

    private static IReadOnlyList<IElement> FoodSearch(BunitContext context, string query = "", IReadOnlyList<FoodGroup>? groups = null, bool loading = false, bool failed = false, Meal meal = Meal.Lunch, FoodGroupKind[]? expanded = null,
        OnlineSearchState online = OnlineSearchState.Idle, IReadOnlyList<OnlineProduct>? products = null, string? country = null, bool onlineExpanded = false, bool noticeVisible = false, bool pick = false, DateOnly? date = null) =>
        Posted(context, null, null).Render<FoodSearchView>(p => p
            .Add(x => x.Meal, meal)
            .Add(x => x.PickMode, pick)
            .Add(x => x.OnScan, () => { })
            .Add(x => x.OnBack, () => { })
            .Add(x => x.Date, date ?? (pick ? null : DashboardSamples.Today))
            .Add(x => x.Today, DashboardSamples.Today)
            .Add(x => x.Query, query)
            .Add(x => x.Groups, groups ?? [])
            .Add(x => x.Expanded, (expanded ?? []).ToHashSet())
            .Add(x => x.OnExpand, (FoodGroupKind _) => { })
            .Add(x => x.Loading, loading)
            .Add(x => x.Failed, failed)
            .Add(x => x.OnQueryChanged, (string _) => { })
            .Add(x => x.OnSelect, (Food _) => { })
            .Add(x => x.OnRetry, () => { })
            .Add(x => x.OnlineState, online)
            .Add(x => x.OnlineProducts, products ?? [])
            .Add(x => x.OnlineCountry, country)
            .Add(x => x.OnlineExpanded, onlineExpanded)
            .Add(x => x.OnlineNoticeVisible, noticeVisible)
            .Add(x => x.OnSearchOnline, () => { })
            .Add(x => x.OnSelectOnline, (OnlineProduct _) => { })
            .Add(x => x.OnExpandOnline, () => { })
            .Add(x => x.OnRetryOnline, () => { }))
            .FindAll("*");

    internal static IReadOnlyList<IElement> Serving(BunitContext context, Food? food, EntryMode mode = EntryMode.Servings, decimal? amount = null, double? grams = null, Meal meal = Meal.Breakfast,
        TimeOnly? suggestedAt = null, bool saving = false, bool saveFailed = false, bool loading = false, bool loadFailed = false, bool editing = false, bool removeFailed = false, bool entryGone = false,
        IReadOnlyList<CalorieTracker.Core.Data.Serving>? servings = null, int? servingId = null, bool addingOwn = false, string? ownLabel = null, decimal? ownAmount = null, string? ownError = null,
        bool? favourite = null, string? snackbar = null, string? snackbarAction = "Undo") =>
        Posted(context, snackbar, snackbarAction).Render<ServingView>(p => p
            .Add(x => x.Favourite, favourite)
            .Add(x => x.OnToggleFavourite, () => { })
            .Add(x => x.Food, food)
            .Add(x => x.Servings, servings ?? [])
            .Add(x => x.ServingId, servingId)
            .Add(x => x.AddingOwn, addingOwn)
            .Add(x => x.OwnLabel, ownLabel)
            .Add(x => x.OwnAmount, ownAmount)
            .Add(x => x.OwnError, ownError)
            .Add(x => x.OnServingChanged, (int _) => { })
            .Add(x => x.OnOwnOpen, () => { })
            .Add(x => x.OnOwnLabelChanged, (string _) => { })
            .Add(x => x.OnOwnAmountChanged, (decimal? _) => { })
            .Add(x => x.OnOwnSave, () => { })
            .Add(x => x.OnOwnCancel, () => { })
            .Add(x => x.OnDeleteOwn, () => { })
            .Add(x => x.Mode, mode)
            .Add(x => x.Amount, amount)
            .Add(x => x.Grams, grams)
            .Add(x => x.Meal, meal)
            .Add(x => x.SuggestedAt, suggestedAt)
            .Add(x => x.Saving, saving)
            .Add(x => x.SaveFailed, saveFailed)
            .Add(x => x.Loading, loading)
            .Add(x => x.LoadFailed, loadFailed)
            .Add(x => x.Editing, editing)
            .Add(x => x.Date, DashboardSamples.Today)
            .Add(x => x.RemoveFailed, removeFailed)
            .Add(x => x.EntryGone, entryGone)
            .Add(x => x.OnSave, () => { })
            .Add(x => x.OnRemove, () => { })
            .Add(x => x.OnModeChanged, (EntryMode _) => { })
            .Add(x => x.OnAmountChanged, (decimal? _) => { })
            .Add(x => x.OnUseServing, () => { })
            .Add(x => x.OnMealChanged, (Meal _) => { })
            .Add(x => x.OnAdd, () => { })
            .Add(x => x.OnRetry, () => { })
            .Add(x => x.OnBack, () => { }))
            .FindAll("*");

    private static IReadOnlyList<IElement> Scan(BunitContext context, ScanState state, Meal meal = Meal.Lunch, DateOnly? date = null) =>
        context.Render<ScanView>(p => p
            .Add(x => x.State, state)
            .Add(x => x.Meal, meal)
            .Add(x => x.Date, date ?? DashboardSamples.Today)
            .Add(x => x.OnSearchByName, () => { })
            .Add(x => x.OnScanAgain, () => { })
            .Add(x => x.OnBack, () => { }))
            .FindAll("*");

    private static IReadOnlyList<IElement> Settings(BunitContext context, string? version = null, ThemePreference theme = ThemePreference.System, decimal? target = null, string? targetInvalidMessage = null) =>
        context.Render<SettingsView>(p => p
            .Add(x => x.Version, version)
            .Add(x => x.Theme, theme)
            .Add(x => x.Target, target)
            .Add(x => x.TargetInvalidMessage, targetInvalidMessage)
            .Add(x => x.OnTargetChanged, (decimal? _) => { })
            .Add(x => x.OnThemeChanged, (ThemePreference _) => { })
            .Add(x => x.OnBack, () => { }))
            .FindAll("*");

    private static IReadOnlyList<IElement> Dashboard(BunitContext context, DaySummary? summary, DateOnly? date = null, bool loading = false, bool loadFailed = false, string? snackbar = null, Meal? foldedMeal = null, Meal? openMeal = null) =>
        Posted(context, snackbar, "Undo").Render<DashboardView>(p => p
            .Add(x => x.Date, date ?? DashboardSamples.Today)
            .Add(x => x.Today, DashboardSamples.Today)
            .Add(x => x.FoldedMeal, foldedMeal)
            .Add(x => x.OpenMeal, openMeal)
            .Add(x => x.Summary, summary)
            .Add(x => x.Loading, loading)
            .Add(x => x.LoadFailed, loadFailed)
            .Add(x => x.OnAdd, (MealAddRequest _) => { })
            .Add(x => x.OnEdit, (EntryEditRequest _) => { })
            .Add(x => x.OnRetry, () => { })
            .Add(x => x.OnSettings, () => { })
            .Add(x => x.OnNavigate, (NavDestination _) => { })
            .Add(x => x.OnScan, (MealAddRequest _) => { }))
            .FindAll("*");

    private static IReadOnlyList<IElement> Trends(BunitContext context, TrendsPeriod period, DateOnly start, TrendsReport? report, bool loading = false, bool loadFailed = false) =>
        context.Render<TrendsView>(p => p
            .Add(x => x.Period, period)
            .Add(x => x.Start, start)
            .Add(x => x.Today, TrendsSamples.Today)
            .Add(x => x.Report, report)
            .Add(x => x.Loading, loading)
            .Add(x => x.LoadFailed, loadFailed)
            .Add(x => x.OnPeriodChanged, (TrendsPeriod _) => { })
            .Add(x => x.OnPrevious, () => { })
            .Add(x => x.OnNext, () => { })
            .Add(x => x.OnSelectDay, (DateOnly _) => { })
            .Add(x => x.OnSelectWeek, (DateOnly _) => { })
            .Add(x => x.OnSelectMonth, (DateOnly _) => { })
            .Add(x => x.OnRetry, () => { })
            .Add(x => x.OnSettings, () => { })
            .Add(x => x.OnNavigate, (NavDestination _) => { })
            .Add(x => x.OnAdd, (MealAddRequest _) => { })
            .Add(x => x.OnScan, (MealAddRequest _) => { }))
            .FindAll("*");

    private static IReadOnlyList<IElement> RecipeEditor(BunitContext context, string name = "", IReadOnlyList<RecipeIngredientRow>? ingredients = null, decimal? finalWeight = null, bool editing = false, bool saving = false, bool saveFailed = false) =>
        context.Render<RecipeEditorView>(p => p
            .Add(x => x.Name, name)
            .Add(x => x.OnNameChanged, (string _) => { })
            .Add(x => x.Ingredients, ingredients ?? [])
            .Add(x => x.OnAmountChanged, (IngredientEdit _) => { })
            .Add(x => x.OnRemoveIngredient, (int _) => { })
            .Add(x => x.FinalWeightGrams, finalWeight)
            .Add(x => x.OnFinalWeightChanged, (decimal? _) => { })
            .Add(x => x.Editing, editing)
            .Add(x => x.Saving, saving)
            .Add(x => x.SaveFailed, saveFailed)
            .Add(x => x.OnAddIngredient, () => { })
            .Add(x => x.OnSave, () => { })
            .Add(x => x.OnBack, () => { })
            .Add(x => x.OnDelete, () => { }))
            .FindAll("*");

    /// <summary>Posts the message (with the action when given) to the context's snackbar before the screen renders, as another screen would; returns the context.</summary>
    private static BunitContext Posted(BunitContext context, string? message, string? action)
    {
        if (message is not null)
        {
            context.Services.GetRequiredService<SnackbarService>().Show(message, action, () => Task.CompletedTask, Timeout.InfiniteTimeSpan);
        }

        return context;
    }
}
