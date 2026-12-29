using CalorieTracker.Core.Data;
using CalorieTracker.UI.Screens;

namespace CalorieTracker.UI.Tests.Screens;

public class RecipeEditorDraftTests
{
    private static readonly Food Eggs = new() { Id = 501, Name = "Eggs, hen, fresh", Unit = FoodUnit.Gram, Kcal = 127 };

    private RecipeEditorDraft draft = null!;

    [SetUp]
    public void SetUp() => draft = new RecipeEditorDraft();

    [Test]
    public void Begin_WithTheSameFoodId_KeepsTheCopy()
    {
        draft.Begin(1);
        draft.Store("Simple cake", [new RecipeIngredientRow(1, Eggs, 100)], null);

        draft.Begin(1);

        Assert.Multiple(() =>
        {
            Assert.That(draft.ForFoodId, Is.EqualTo(1));
            Assert.That(draft.HasContent, Is.True);
            Assert.That(draft.Name, Is.EqualTo("Simple cake"));
            Assert.That(draft.Ingredients, Is.EqualTo(new[] { new RecipeIngredientRow(1, Eggs, 100m) }));
        });
    }

    [Test]
    public void Begin_WithADifferentFoodId_ClearsTheCopy()
    {
        draft.Begin(1);
        draft.Store("Simple cake", [new RecipeIngredientRow(1, Eggs, 100)], 720);

        draft.Begin(2);

        Assert.Multiple(() =>
        {
            Assert.That(draft.ForFoodId, Is.EqualTo(2));
            Assert.That(draft.HasContent, Is.False);
            Assert.That(draft.Name, Is.Empty);
            Assert.That(draft.Ingredients, Is.Empty);
            Assert.That(draft.FinalWeightGrams, Is.Null);
        });
    }

    [Test]
    public void AddIngredient_ContinuesTheLineIdsPastEveryStoredOne()
    {
        draft.Store("Simple cake", [new RecipeIngredientRow(5, Eggs, 100), new RecipeIngredientRow(9, Eggs, 200)], null);

        draft.AddIngredient(Eggs);

        Assert.That(draft.Ingredients.Select(row => row.LineId), Is.EqualTo(new[] { 5, 9, 10 }));
    }

    [Test]
    public void AddIngredient_OnAnEmptyDraft_StartsAtLineIdOne()
    {
        draft.AddIngredient(Eggs);

        Assert.That(draft.Ingredients.Select(row => row.LineId), Is.EqualTo(new[] { 1 }));
    }

    [Test]
    public void Clear_ForgetTheCopy_SoTheNextOpenStartsFresh()
    {
        draft.Begin(1);
        draft.Store("Simple cake", [new RecipeIngredientRow(1, Eggs, 100)], 720);

        draft.Clear();

        Assert.Multiple(() =>
        {
            Assert.That(draft.ForFoodId, Is.Null);
            Assert.That(draft.HasContent, Is.False);
        });

        draft.AddIngredient(Eggs);
        Assert.That(draft.Ingredients.Single().LineId, Is.EqualTo(1));
    }
}
