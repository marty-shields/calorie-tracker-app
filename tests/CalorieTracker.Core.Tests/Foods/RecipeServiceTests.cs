using CalorieTracker.Core.Data;
using CalorieTracker.Core.Foods;
using Microsoft.Extensions.Logging.Testing;
using SQLite;

namespace CalorieTracker.Core.Tests.Foods;

/// <summary>The recipe store and service over a temporary database: what a save writes, the final-weight override, the recompute, and the delete leaving diary entries alone.</summary>
public class RecipeServiceTests
{
    private string databasePath = "";
    private SQLiteAsyncConnection connection = null!;
    private DatabaseGate gate = null!;
    private RecipeStore store = null!;
    private RecipeService service = null!;

    [SetUp]
    public async Task SetUp()
    {
        databasePath = TempDatabase.NewPath();
        connection = new SQLiteAsyncConnection(databasePath);
        await connection.CreateTableAsync<Food>();
        await connection.CreateTableAsync<Serving>();
        await connection.CreateTableAsync<DiaryEntry>();
        await connection.CreateTableAsync<Favourite>();
        await connection.CreateTableAsync<Recipe>();
        await connection.CreateTableAsync<RecipeIngredient>();
        gate = new DatabaseGate();
        store = new RecipeStore(connection, gate);
        service = new RecipeService(store, new FakeLogger<RecipeService>());
    }

    [TearDown]
    public async Task TearDown()
    {
        await connection.CloseAsync();
        File.Delete(databasePath);
    }

    private async Task<int> Ingredient(string name, double kcal, double protein = 0, double carbs = 0, double fat = 0)
    {
        var food = new Food
        {
            Source = FoodSource.CoFID,
            SourceId = name,
            Name = name,
            SearchText = name.ToLowerInvariant(),
            Unit = FoodUnit.Gram,
            Type = FoodType.Food,
            Kcal = kcal,
            ProteinG = protein,
            CarbsG = carbs,
            FatG = fat,
        };
        await connection.InsertAsync(food);
        return food.Id;
    }

    private Task<int> Count(string table) =>
        connection.ExecuteScalarAsync<int>($"SELECT COUNT(*) FROM {table}");

    [Test]
    public async Task Save_CreatesAnOwnFoodWithTheComputedValues_AndGetReadsItBack()
    {
        var oats = await Ingredient("Oats", 379, 13, 60, 7);
        var milk = await Ingredient("Milk", 47, 3.3, 5, 1.5);

        var result = await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, 80), new RecipeIngredientInput(milk, 200)], null);

        Assert.Multiple(async () =>
        {
            Assert.That(result.Status, Is.EqualTo(RecipeSaveStatus.Saved));
            var food = await connection.Table<Food>().Where(f => f.Id == result.FoodId).FirstOrDefaultAsync();
            Assert.That(food, Is.Not.Null);
            Assert.That(food!.Source, Is.EqualTo(FoodSource.CustomCreated));
            Assert.That(food.SourceId, Does.StartWith("recipe-"));
            Assert.That(food.Unit, Is.EqualTo(FoodUnit.Gram));
            Assert.That(food.Type, Is.EqualTo(FoodType.Food));
            Assert.That(food.Name, Is.EqualTo("Porridge"));
            Assert.That(food.SearchText, Is.EqualTo("porridge"));
            Assert.That(food.Kcal, Is.EqualTo(141.9));
            Assert.That(food.ProteinG, Is.EqualTo(6.1));
            Assert.That(await Count("Recipe"), Is.EqualTo(1));
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM RecipeIngredient WHERE RecipeFoodId = ?", result.FoodId), Is.EqualTo(2));

            var read = await service.GetAsync(result.FoodId);
            Assert.That(read.Status, Is.EqualTo(RecipeReadStatus.Found));
            Assert.That(read.Food!.Id, Is.EqualTo(result.FoodId));
            Assert.That(read.FinalWeightGrams, Is.Null);
            Assert.That(read.Ingredients.Select(i => i.Food.Name), Is.EqualTo(new[] { "Oats", "Milk" }));
            Assert.That(read.Ingredients.Select(i => i.Amount), Is.EqualTo(new double[] { 80, 200 }));
        });
    }

    [Test]
    public async Task Save_WithAFinalWeight_StoresIt_AndDividesByIt()
    {
        var oats = await Ingredient("Oats", 379, 13, 60, 7);
        var milk = await Ingredient("Milk", 47, 3.3, 5, 1.5);

        var result = await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, 80), new RecipeIngredientInput(milk, 200)], 500);

        Assert.Multiple(async () =>
        {
            Assert.That(result.Status, Is.EqualTo(RecipeSaveStatus.Saved));
            var food = await connection.Table<Food>().Where(f => f.Id == result.FoodId).FirstOrDefaultAsync();
            // The same 397.2 kcal over the weighed 500 g instead of the 280 g in use.
            Assert.That(food!.Kcal, Is.EqualTo(79.4));
            var read = await service.GetAsync(result.FoodId);
            Assert.That(read.FinalWeightGrams, Is.EqualTo(500));
        });
    }

    [Test]
    public async Task Save_RejectsAMissingNameNoIngredientsABadAmountABadWeight_AndWritesNothing()
    {
        var oats = await Ingredient("Oats", 379);
        var one = new[] { new RecipeIngredientInput(oats, 100) };

        Assert.Multiple(async () =>
        {
            Assert.That((await service.SaveAsync("  ", one, null)).Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That((await service.SaveAsync("Porridge", [], null)).Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That((await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, -5)], null)).Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That((await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, double.NaN)], null)).Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That((await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, double.PositiveInfinity)], null)).Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That((await service.SaveAsync("Porridge", one, double.PositiveInfinity)).Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That((await service.SaveAsync(new string('a', FoodService.MaxNameLength + 1), one, null)).Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That((await service.SaveAsync("Porridge", one, 0)).Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That((await service.SaveAsync("Porridge", one, -10)).Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That(await Count("Food"), Is.EqualTo(1));
            Assert.That(await Count("Recipe"), Is.Zero);
            Assert.That(await Count("RecipeIngredient"), Is.Zero);
        });
    }

    [Test]
    public async Task Save_UpdatesAnExistingRecipe_ReplacingItsIngredients()
    {
        var oats = await Ingredient("Oats", 379, 13, 60, 7);
        var milk = await Ingredient("Milk", 47, 3.3, 5, 1.5);
        var created = await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, 80), new RecipeIngredientInput(milk, 200)], null);

        var updated = await service.SaveAsync("Big porridge", [new RecipeIngredientInput(oats, 100)], null, created.FoodId);

        Assert.Multiple(async () =>
        {
            Assert.That(updated.Status, Is.EqualTo(RecipeSaveStatus.Saved));
            Assert.That(updated.FoodId, Is.EqualTo(created.FoodId));
            var food = await connection.Table<Food>().Where(f => f.Id == created.FoodId).FirstOrDefaultAsync();
            Assert.That(food!.Name, Is.EqualTo("Big porridge"));
            Assert.That(food.SearchText, Is.EqualTo("big porridge"));
            Assert.That(food.SourceId, Does.StartWith("recipe-"));
            // Oats alone: 100 g of 379 per 100 is 379 per 100.
            Assert.That(food.Kcal, Is.EqualTo(379));
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM RecipeIngredient WHERE RecipeFoodId = ?", created.FoodId), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Save_WithAMissingIngredientFood_WritesNothing()
    {
        var result = await service.SaveAsync("Porridge", [new RecipeIngredientInput(9999, 100)], null);

        Assert.Multiple(async () =>
        {
            Assert.That(result.Status, Is.EqualTo(RecipeSaveStatus.Rejected));
            Assert.That(await Count("Food"), Is.Zero);
            Assert.That(await Count("Recipe"), Is.Zero);
            Assert.That(await Count("RecipeIngredient"), Is.Zero);
        });
    }

    [Test]
    public async Task Save_WithAMissingFoodToEdit_ReturnsFoodNotFound()
    {
        var oats = await Ingredient("Oats", 379);

        var result = await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, 100)], null, 9999);

        Assert.Multiple(async () =>
        {
            Assert.That(result.Status, Is.EqualTo(RecipeSaveStatus.FoodNotFound));
            Assert.That(await Count("Recipe"), Is.Zero);
        });
    }

    [Test]
    public async Task Save_WithANonRecipeFoodToEdit_ReturnsFoodNotFound_AndLeavesItAlone()
    {
        var oats = await Ingredient("Oats", 379);
        var flour = await Ingredient("Flour", 341);

        var result = await service.SaveAsync("Fake porridge", [new RecipeIngredientInput(flour, 100)], null, oats);

        Assert.Multiple(async () =>
        {
            Assert.That(result.Status, Is.EqualTo(RecipeSaveStatus.FoodNotFound));
            var food = await connection.Table<Food>().Where(f => f.Id == oats).FirstOrDefaultAsync();
            Assert.That(food!.Name, Is.EqualTo("Oats"));
            Assert.That(food.Kcal, Is.EqualTo(379));
            Assert.That(await Count("Recipe"), Is.Zero);
            Assert.That(await Count("RecipeIngredient"), Is.Zero);
        });
    }

    [Test]
    public async Task Delete_RemovesTheRecipeFood_AndKeepsTheDiaryEntries()
    {
        var oats = await Ingredient("Oats", 379);
        var created = await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, 80)], null);
        await connection.InsertAsync(new DiaryEntry { Date = "2031-07-19", Meal = Meal.Lunch, FoodId = created.FoodId, Amount = 100 });
        await connection.InsertAsync(new Serving { FoodId = created.FoodId, Label = "bowl", Amount = 80, Source = ServingSource.User });
        await connection.InsertAsync(new Favourite { FoodId = created.FoodId, CreatedAt = DateTimeOffset.UtcNow });

        var deleted = await service.DeleteAsync(created.FoodId);

        Assert.Multiple(async () =>
        {
            Assert.That(deleted.Status, Is.EqualTo(RecipeDeleteStatus.Deleted));
            Assert.That(await Count("Food"), Is.EqualTo(1));
            Assert.That(await Count("Recipe"), Is.Zero);
            Assert.That(await Count("RecipeIngredient"), Is.Zero);
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Serving WHERE FoodId = ?", created.FoodId), Is.Zero);
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Favourite WHERE FoodId = ?", created.FoodId), Is.Zero);
            // The diary entry keeps what it logged; only the ingredient food is left.
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM DiaryEntry WHERE FoodId = ?", created.FoodId), Is.EqualTo(1));
        });
    }

    [Test]
    public async Task Delete_DropsTheIngredientRowsOfRecipesThatUsedTheRecipe()
    {
        var oats = await Ingredient("Oats", 379);
        var cake = await service.SaveAsync("Simple cake", [new RecipeIngredientInput(oats, 100)], null);
        var soup = await service.SaveAsync("Oat soup", [new RecipeIngredientInput(cake.FoodId, 200), new RecipeIngredientInput(oats, 50)], null);

        var deleted = await service.DeleteAsync(cake.FoodId);

        Assert.Multiple(async () =>
        {
            Assert.That(deleted.Status, Is.EqualTo(RecipeDeleteStatus.Deleted));
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM RecipeIngredient WHERE IngredientFoodId = ?", cake.FoodId), Is.Zero);
            var read = await service.GetAsync(soup.FoodId);
            Assert.That(read.Status, Is.EqualTo(RecipeReadStatus.Found));
            Assert.That(read.Ingredients.Select(i => i.Food.Name), Is.EqualTo(new[] { "Oats" }));
        });
    }

    [Test]
    public async Task Delete_WhenNoRecipe_ReturnsFoodNotFound()
    {
        var result = await service.DeleteAsync(9999);

        Assert.That(result.Status, Is.EqualTo(RecipeDeleteStatus.FoodNotFound));
    }

    [Test]
    public async Task RecomputeAll_FollowsAChangedIngredient()
    {
        var oats = await Ingredient("Oats", 379, 13, 60, 7);
        var created = await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, 80)], null);
        await connection.ExecuteAsync("UPDATE Food SET Kcal = 400 WHERE Id = ?", oats);

        var recomputed = await service.RecomputeAllAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(recomputed, Is.EqualTo(1));
            var food = await connection.Table<Food>().Where(f => f.Id == created.FoodId).FirstOrDefaultAsync();
            // 80 g of 400 per 100 is 320 kcal over 80 g, so 400 per 100.
            Assert.That(food!.Kcal, Is.EqualTo(400));
        });
    }

    [Test]
    public async Task RecomputeAll_RemovesARecipeRowWhoseFoodIsGone()
    {
        var oats = await Ingredient("Oats", 379);
        var created = await service.SaveAsync("Porridge", [new RecipeIngredientInput(oats, 80)], null);
        await connection.ExecuteAsync("DELETE FROM Food WHERE Id = ?", created.FoodId);

        var recomputed = await service.RecomputeAllAsync();

        Assert.Multiple(async () =>
        {
            Assert.That(recomputed, Is.Zero);
            Assert.That(await Count("Recipe"), Is.Zero);
        });
    }

    [Test]
    public async Task GetAsync_WhenNoRecipe_ReturnsFoodNotFound()
    {
        var result = await service.GetAsync(9999);

        Assert.That(result.Status, Is.EqualTo(RecipeReadStatus.FoodNotFound));
    }
}
