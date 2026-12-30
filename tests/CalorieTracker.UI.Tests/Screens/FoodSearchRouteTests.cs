using CalorieTracker.Core.Data;
using CalorieTracker.UI.Navigation;

namespace CalorieTracker.UI.Tests.Screens;

public class FoodSearchRouteTests
{
    [Test]
    public void AddUrl_NamesTheMealAndOptionallyTheDayAndQuery()
    {
        Assert.Multiple(() =>
        {
            Assert.That(FoodSearchRoute.AddUrl(Meal.Lunch), Is.EqualTo("/foods?meal=Lunch"));
            Assert.That(FoodSearchRoute.AddUrl(Meal.Snacks, new DateOnly(2031, 7, 4)), Is.EqualTo("/foods?meal=Snacks&date=2031-07-04"));
            Assert.That(FoodSearchRoute.AddUrl(Meal.Lunch, null, "a&b"), Is.EqualTo("/foods?meal=Lunch&q=a%26b"));
            Assert.That(FoodSearchRoute.AddUrl(Meal.Lunch, new DateOnly(2031, 7, 4), "oat"), Is.EqualTo("/foods?meal=Lunch&date=2031-07-04&q=oat"));
            Assert.That(FoodSearchRoute.AddUrl(Meal.Lunch, null, ""), Is.EqualTo("/foods?meal=Lunch"));
        });
    }

    [Test]
    public void TheFoodsPage_IgnoresAnOldTypeValue()
    {
        var page = RepoFiles.Read("src", "CalorieTracker.App", "Components", "Pages", "Foods.razor");

        Assert.Multiple(() =>
        {
            Assert.That(page, Does.Not.Contain("Name = \"type\""));
            Assert.That(page, Does.Not.Contain("Filter"));
        });
    }

    [Test]
    public void TheFoodsPage_ComesBackToTheSearchFromServing()
    {
        var page = RepoFiles.Read("src", "CalorieTracker.App", "Components", "Pages", "Foods.razor");

        Assert.That(page, Does.Contain("FoodSearchRoute.AddUrl(meal, date, request.Query)"));
    }

    [Test]
    public void TheFoodsPage_BackGoesToTheDayWhenOneIsGiven()
    {
        var page = RepoFiles.Read("src", "CalorieTracker.App", "Components", "Pages", "Foods.razor");

        Assert.That(page, Does.Contain("OnBack=\"@(() => Navigation.GoTo(pick ? EditorUrl : date is { } day ? DashboardRoute.Url(day) : \"/\"))\""));
    }

    [Test]
    public void TheServingPage_AfterAddGoesToTheGivenDayWithTheMealOpened()
    {
        var serving = RepoFiles.Read("src", "CalorieTracker.App", "Components", "Pages", "Serving.razor");
        var foods = RepoFiles.Read("src", "CalorieTracker.App", "Components", "Pages", "Foods.razor");

        Assert.Multiple(() =>
        {
            Assert.That(serving, Does.Contain("OnAdded=\"@(meal => Navigation.GoTo(DashboardRoute.Url(RouteDate.Parse(DateText), meal)))\""));
            Assert.That(foods, Does.Contain("ServingRoute.Url(request.Food.Id, meal, date, backTo:"));
            Assert.That(foods, Does.Not.Contain("meal, date, returnTo"));
        });
    }

    [Test]
    public void TheHomePage_OpensTheDateQueryAndSendsAMealPlusToSearchForThatDay()
    {
        var home = RepoFiles.Read("src", "CalorieTracker.App", "Components", "Pages", "Home.razor");

        Assert.Multiple(() =>
        {
            Assert.That(home, Does.Contain("[SupplyParameterFromQuery(Name = \"date\")]"));
            Assert.That(home, Does.Contain("<DashboardPage Date=\"date\""));
            Assert.That(home, Does.Contain("RouteDate.Parse(DateText)"));
            Assert.That(home, Does.Contain("OnAdd=\"@(request => Navigation.GoTo(FoodSearchRoute.AddUrl(request.Meal, request.Date)))\""));
        });
    }

    [Test]
    public void TheFoodsPage_WithoutAMeal_TakesTheMealFromTheMealWindows()
    {
        var page = RepoFiles.Read("src", "CalorieTracker.App", "Components", "Pages", "Foods.razor");

        Assert.Multiple(() =>
        {
            Assert.That(page, Does.Contain("ServingRoute.ParseMeal(MealText) ?? MealWindows.MealFor(TimeOnly.FromDateTime(Time.GetLocalNow().DateTime))"));
            Assert.That(page, Does.Contain("@inject TimeProvider Time"));
            Assert.That(page, Does.Not.Contain("Meal?"));
        });
    }

    [Test]
    public void TheFoodsPage_ScanButtonOpensTheScannerForTheSameMealAndDayAndComesBack()
    {
        var page = RepoFiles.Read("src", "CalorieTracker.App", "Components", "Pages", "Foods.razor");

        Assert.That(page, Does.Contain("OnScan=\"@(typed => Navigation.GoTo(pick ? ScanRoute.PickUrl(meal, date, EditorUrl) : ScanRoute.AddUrl(meal, date, FoodSearchRoute.AddUrl(meal, date, typed))))\""));
    }

    [Test]
    public void PickUrl_MarksPickMode_AndEscapesTheBackRoute()
    {
        Assert.Multiple(() =>
        {
            Assert.That(FoodSearchRoute.PickUrl(), Is.EqualTo("/foods?pick=1"));
            Assert.That(FoodSearchRoute.PickUrl("/recipes?food=42"), Is.EqualTo("/foods?pick=1&back=%2Frecipes%3Ffood%3D42"));
        });
    }

    [Test]
    public void DashboardRoute_OpensTheDay() =>
        Assert.That(DashboardRoute.Url(new DateOnly(2031, 7, 4)), Is.EqualTo("/?date=2031-07-04"));

    [Test]
    public void DashboardRoute_WithNoDay_IsToday() =>
        Assert.That(DashboardRoute.Url(null), Is.EqualTo("/"));

    [Test]
    public void DashboardRoute_CarriesTheMealToOpenWithOrWithoutTheDay() =>
        Assert.Multiple(() =>
        {
            Assert.That(DashboardRoute.Url(new DateOnly(2031, 7, 4), Meal.Lunch), Is.EqualTo("/?date=2031-07-04&meal=Lunch"));
            Assert.That(DashboardRoute.Url(null, Meal.Snacks), Is.EqualTo("/?meal=Snacks"));
            Assert.That(DashboardRoute.Url(null), Is.EqualTo("/"));
        });

    [Test]
    public void TheHomePage_TakesTheMealQueryAndOpensItOnTheDashboard()
    {
        var home = RepoFiles.Read("src", "CalorieTracker.App", "Components", "Pages", "Home.razor");

        Assert.Multiple(() =>
        {
            Assert.That(home, Does.Contain("[SupplyParameterFromQuery(Name = \"meal\")]"));
            Assert.That(home, Does.Contain("ServingRoute.ParseMeal(MealText)"));
            Assert.That(home, Does.Contain("<DashboardPage Date=\"date\" OpenMeal=\"openMeal\""));
        });
    }

    [TestCase("2031-07-04", "2031-07-04")]
    [TestCase("2031-7-4", null)]
    [TestCase("04/07/2031", null)]
    [TestCase("2031-02-30", null)]
    [TestCase("", null)]
    [TestCase(null, null)]
    public void RouteDate_ParsesTheDateQueryOrGivesNull(string? text, string? expected) =>
        Assert.That(RouteDate.Parse(text)?.ToString("yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture), Is.EqualTo(expected));
}

