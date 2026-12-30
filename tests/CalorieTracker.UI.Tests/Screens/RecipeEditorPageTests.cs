using AngleSharp.Dom;
using CalorieTracker.Core;
using CalorieTracker.Core.Data;
using CalorieTracker.Core.Foods;
using CalorieTracker.UI.Screens;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using SQLite;

namespace CalorieTracker.UI.Tests.Screens;

/// <summary>The recipe editor page over Core's real services and a temporary database, since they have no interfaces to fake.</summary>
public class RecipeEditorPageTests : ComponentTestBase
{
    private string databasePath = "";
    private SQLiteAsyncConnection connection = null!;
    private ServiceProvider core = null!;
    private RecipeService recipes = null!;
    private RecipeEditorDraft draft = null!;

    [SetUp]
    public async Task SetUp()
    {
        databasePath = Path.Combine(Path.GetTempPath(), $"calorietracker-ui-{Guid.NewGuid():N}.db3");
        core = new ServiceCollection()
            .AddSingleton(typeof(Microsoft.Extensions.Logging.ILogger<>), typeof(NullLogger<>))
            .AddCore(databasePath)
            .BuildServiceProvider();
        await core.GetRequiredService<IDatabaseInitializer>().InitializeAsync();
        connection = new SQLiteAsyncConnection(databasePath);
        recipes = core.GetRequiredService<RecipeService>();
        draft = new RecipeEditorDraft();
        Context.Services.AddSingleton(recipes);
        Context.Services.AddSingleton(draft);
    }

    [TearDown]
    public async Task TearDown()
    {
        await connection.CloseAsync();
        await core.DisposeAsync();
        File.Delete(databasePath);
    }

    private async Task<Food> Ingredient(string name)
    {
        var food = new Food
        {
            Source = FoodSource.CoFID,
            SourceId = name,
            Name = name,
            SearchText = name.ToLowerInvariant(),
            Unit = FoodUnit.Gram,
            Type = FoodType.Food,
            Kcal = 379,
            ProteinG = 13,
            CarbsG = 60,
            FatG = 7,
        };
        await connection.InsertAsync(food);
        return food;
    }

    private Task<int> Count(string table) =>
        connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {table}");

    private IRenderedComponent<RecipeEditorPage> Render(int? foodId, Action<int>? onSaved = null, Action? onBack = null) =>
        Context.Render<RecipeEditorPage>(p =>
        {
            p.Add(x => x.FoodId, foodId);
            if (onSaved is not null)
            {
                p.Add(x => x.OnSaved, onSaved);
            }

            if (onBack is not null)
            {
                p.Add(x => x.OnBack, onBack);
            }
        });

    /// <summary>The dialog's button carrying the given text, as its confirm or cancel action.</summary>
    private static IElement Button(IElement dialog, string text) =>
        dialog.QuerySelectorAll("button").Single(b => b.TextContent.Trim() == text);

    [Test]
    public async Task SavingARestoredDraft_SavesTheRecipe_AndRaisesOnSavedWithItsFoodId_AndClearsTheDraft()
    {
        var oats = await Ingredient("Oats");
        draft.Begin(null);
        draft.Store("Simple cake", [new RecipeIngredientRow(1, oats, 100)], null);
        var saved = new List<int>();
        var cut = Render(null, onSaved: saved.Add);

        cut.Find("[data-testid=recipe-save]").Click();
        cut.WaitForState(() => saved.Count == 1);

        Assert.Multiple(async () =>
        {
            Assert.That(saved, Has.Count.EqualTo(1));
            Assert.That(saved[0], Is.GreaterThan(0));
            Assert.That(draft.HasContent, Is.False);
            var savedId = saved[0];
            var food = await connection.Table<Food>().Where(f => f.Id == savedId).FirstOrDefaultAsync();
            Assert.That(food!.Source, Is.EqualTo(FoodSource.CustomCreated));
            Assert.That(food.Name, Is.EqualTo("Simple cake"));
            Assert.That(await Count("Recipe"), Is.EqualTo(1));
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM RecipeIngredient"), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task DeletingAStoredRecipe_RemovesIt_AndRaisesOnBack_AndClearsTheDraft()
    {
        var oats = await Ingredient("Oats");
        var created = await recipes.SaveAsync("Simple cake", [new RecipeIngredientInput(oats.Id, 100)], null);
        var back = 0;
        var cut = Render(created.FoodId, onBack: () => back++);
        cut.WaitForState(() => draft.Name == "Simple cake");

        cut.Find("[data-testid=recipe-delete]").Click();
        Button(cut.Find("[data-testid=recipe-delete-dialog]"), "Delete").Click();
        cut.WaitForState(() => back == 1);

        Assert.Multiple(async () =>
        {
            Assert.That(back, Is.EqualTo(1));
            Assert.That(draft.HasContent, Is.False);
            Assert.That(await Count("Food"), Is.EqualTo(1));
            Assert.That(await Count("Recipe"), Is.Zero);
            Assert.That(await Count("RecipeIngredient"), Is.Zero);
        });
    }

    [Test]
    public async Task AStoredDraft_ForTheSameFood_RestoresOverTheRecipe()
    {
        var oats = await Ingredient("Oats");
        var created = await recipes.SaveAsync("Simple cake", [new RecipeIngredientInput(oats.Id, 100)], null);
        draft.Begin(created.FoodId);
        draft.Store("Unsaved name", [new RecipeIngredientRow(1, oats, 150)], null);

        var cut = Render(created.FoodId);

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find("[data-testid=recipe-name]").GetAttribute("value"), Is.EqualTo("Unsaved name"));
            Assert.That(cut.Find("[data-testid=recipe-ingredient-amount-1]").GetAttribute("value"), Is.EqualTo("150"));
        });
    }

    [Test]
    public async Task ADraftLeftForAnotherRecipe_IsCleared_AndTheRecipeLoads()
    {
        var oats = await Ingredient("Oats");
        var first = await recipes.SaveAsync("First cake", [new RecipeIngredientInput(oats.Id, 100)], null);
        var second = await recipes.SaveAsync("Second cake", [new RecipeIngredientInput(oats.Id, 200)], null);
        draft.Begin(first.FoodId);
        draft.Store("Unsaved name", [new RecipeIngredientRow(1, oats, 150)], null);

        var cut = Render(second.FoodId);
        cut.WaitForState(() => draft.Name == "Second cake");

        Assert.Multiple(() =>
        {
            Assert.That(cut.Find("[data-testid=recipe-name]").GetAttribute("value"), Is.EqualTo("Second cake"));
            Assert.That(cut.Find("[data-testid=recipe-ingredient-amount-1]").GetAttribute("value"), Is.EqualTo("200"));
        });
    }
}
