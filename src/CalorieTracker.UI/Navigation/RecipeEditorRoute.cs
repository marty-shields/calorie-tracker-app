using System.Globalization;

namespace CalorieTracker.UI.Navigation;

/// <summary>The recipe editor's route, so a screen opens it for a new recipe or to edit one, and the ingredient picker can come back to it.</summary>
public static class RecipeEditorRoute
{
    public const string Template = "/recipes";

    /// <summary>The route that builds a new recipe.</summary>
    public static string NewUrl() => Template;

    /// <summary>The route that edits the recipe stored under this food id.</summary>
    public static string EditUrl(int foodId) => $"{Template}?food={foodId.ToString(CultureInfo.InvariantCulture)}";

    /// <summary>The food id named by a query value, or null when it is missing or not a positive whole number.</summary>
    public static int? ParseFoodId(string? text) => ServingRoute.ParseId(text);
}
