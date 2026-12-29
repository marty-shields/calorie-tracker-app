using CalorieTracker.UI.Navigation;

namespace CalorieTracker.UI.Tests.Navigation;

public class RecipeEditorRouteTests
{
    [Test]
    public void NewUrl_IsTheTemplate() =>
        Assert.That(RecipeEditorRoute.NewUrl(), Is.EqualTo("/recipes"));

    [Test]
    public void EditUrl_CarriesTheFoodId() =>
        Assert.That(RecipeEditorRoute.EditUrl(42), Is.EqualTo("/recipes?food=42"));

    [TestCase(null, null)]
    [TestCase("", null)]
    [TestCase("abc", null)]
    [TestCase("0", null)]
    [TestCase("-1", null)]
    [TestCase("1.5", null)]
    [TestCase(" 42", null)]
    [TestCase("42", 42)]
    public void ParseFoodId_ParsesAPositiveWholeNumberOrGivesNull(string? text, int? expected) =>
        Assert.That(RecipeEditorRoute.ParseFoodId(text), Is.EqualTo(expected));
}
