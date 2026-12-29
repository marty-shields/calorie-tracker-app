using AngleSharp.Dom;
using CalorieTracker.Core.Data;
using CalorieTracker.UI.Screens;
using CalorieTracker.UI.Stories.Stories.Screens;

namespace CalorieTracker.UI.Tests.Screens;

public class RecipeEditorViewTests : ComponentTestBase
{
    private static readonly Food Eggs = new() { Id = 501, Name = "Eggs, hen, fresh", Unit = FoodUnit.Gram, Kcal = 127, ProteinG = 13, CarbsG = 0.7, FatG = 9 };

    private IRenderedComponent<RecipeEditorView> Render(string name = "", IReadOnlyList<RecipeIngredientRow>? ingredients = null, decimal? finalWeight = null,
        bool editing = false, bool dirty = false, bool saving = false, bool saveFailed = false, Action? onSave = null, Action? onBack = null, Action? onDelete = null) =>
        Context.Render<RecipeEditorView>(p => p
            .Add(x => x.Name, name)
            .Add(x => x.OnNameChanged, (string _) => { })
            .Add(x => x.Ingredients, ingredients ?? [])
            .Add(x => x.OnAmountChanged, (IngredientEdit _) => { })
            .Add(x => x.OnRemoveIngredient, (int _) => { })
            .Add(x => x.FinalWeightGrams, finalWeight)
            .Add(x => x.OnFinalWeightChanged, (decimal? _) => { })
            .Add(x => x.Editing, editing)
            .Add(x => x.Dirty, dirty)
            .Add(x => x.Saving, saving)
            .Add(x => x.SaveFailed, saveFailed)
            .Add(x => x.OnAddIngredient, () => { })
            .Add(x => x.OnSave, () => onSave?.Invoke())
            .Add(x => x.OnBack, () => onBack?.Invoke())
            .Add(x => x.OnDelete, () => onDelete?.Invoke()));

    private static bool SaveDisabled(IRenderedComponent<RecipeEditorView> cut) => cut.Find("[data-testid=recipe-save]").HasAttribute("disabled");

    [Test]
    public void Save_IsDisabled_WithoutANameOrIngredients()
    {
        Assert.That(SaveDisabled(Render()), Is.True);
    }

    [Test]
    public void Save_IsDisabled_WithANameButNoIngredients()
    {
        Assert.That(SaveDisabled(Render(name: "Simple cake")), Is.True);
    }

    [Test]
    public void Save_IsDisabled_WhenAnIngredientAmountIsZero()
    {
        Assert.That(SaveDisabled(Render(name: "Simple cake", ingredients: [new(1, Eggs, 0)])), Is.True);
    }

    [Test]
    public void Save_IsEnabled_WithANameAndAPositiveAmount()
    {
        Assert.That(SaveDisabled(Render(name: "Simple cake", ingredients: [new(1, Eggs, 100)])), Is.False);
    }

    [Test]
    public void Save_FiresWhenEnabled()
    {
        var saved = 0;
        var cut = Render(name: "Simple cake", ingredients: [new(1, Eggs, 100)], onSave: () => saved++);
        cut.Find("[data-testid=recipe-save]").Click();
        Assert.That(saved, Is.EqualTo(1));
    }

    [Test]
    public void TotalSize_IsTheSumOfAmounts_WithMillilitresCountedAsAGram()
    {
        var cut = Render(name: "Simple cake", ingredients: RecipeEditorSamples.Cake);
        Assert.That(cut.Find("[data-testid=recipe-total-weight]").TextContent, Is.EqualTo("850"));
    }

    [Test]
    public void FinalWeight_OverridesTheTotalSize()
    {
        var cut = Render(name: "Simple cake", ingredients: RecipeEditorSamples.Cake, finalWeight: RecipeEditorSamples.Weighed);
        Assert.That(cut.Find("[data-testid=recipe-total-weight]").TextContent, Is.EqualTo("720"));
    }

    [Test]
    public void DeleteRecipe_AskedBeforeRemoving_AStoredRecipe()
    {
        var deleted = 0;
        var cut = Render(name: "Simple cake", ingredients: [new(1, Eggs, 100)], editing: true, onDelete: () => deleted++);

        cut.Find("[data-testid=recipe-delete]").Click();
        var dialog = cut.Find("[data-testid=recipe-delete-dialog]");
        Assert.That(dialog.TextContent, Does.Contain("Delete recipe?"));

        Button(dialog, "Delete").Click();
        Assert.That(deleted, Is.EqualTo(1));
    }

    [Test]
    public void BackWithUnsavedChanges_AsksToDiscard_ThenLeaves()
    {
        var left = 0;
        var cut = Render(name: "Simple cake", ingredients: [new(1, Eggs, 100)], dirty: true, onBack: () => left++);

        cut.Find("[data-testid=back]").Click();
        Assert.That(cut.FindAll("[data-testid=recipe-discard-dialog]"), Is.Not.Empty);
        Assert.That(left, Is.EqualTo(0));

        Button(cut.Find("[data-testid=recipe-discard-dialog]"), "Discard").Click();
        Assert.That(left, Is.EqualTo(1));
    }

    [Test]
    public void BackWithoutChanges_LeavesAtOnce()
    {
        var left = 0;
        var cut = Render(onBack: () => left++);
        cut.Find("[data-testid=back]").Click();
        Assert.That(left, Is.EqualTo(1));
        Assert.That(cut.FindAll("[data-testid=recipe-discard-dialog]"), Is.Empty);
    }

    /// <summary>The dialog's button carrying the given text, as its confirm or cancel action.</summary>
    private static IElement Button(IElement dialog, string text) =>
        dialog.QuerySelectorAll("button").Single(b => b.TextContent.Trim() == text);
}
