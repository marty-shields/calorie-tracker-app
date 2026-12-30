namespace CalorieTracker.E2E.Tests.Screens;

/// <summary>The recipe editor: the name, the ingredient rows, the totals and Save.</summary>
public sealed class RecipeEditorScreen(WebView web)
{
    /// <summary>The editor's title while making a new recipe.</summary>
    public const string Title = "New recipe";

    /// <summary>The editor's title while editing a stored recipe.</summary>
    public const string EditTitle = "Edit recipe";

    public string ScreenTitle() => web.Text("screen-title");

    /// <summary>Waits until the editor has opened.</summary>
    public void WaitUntilOpen() => web.WaitUntil(() => web.Exists("recipe-editor"), "the recipe editor didn't open");

    public void Type(string testId, string text) => web.Type(testId, text);

    public void Tap(string testId) => web.Tap(testId);

    /// <summary>The ingredient rows, each its food title and amount. Excludes each row's amount field and remove button.</summary>
    public IReadOnlyList<string> Ingredients() => web.FindAll(Row).Select(row => row.Text.Trim()).ToList();

    private const string Row =
        "[data-testid^=\"recipe-ingredient-\"]:not([data-testid*=\"-amount-\"]):not([data-testid*=\"-remove-\"])";
}
