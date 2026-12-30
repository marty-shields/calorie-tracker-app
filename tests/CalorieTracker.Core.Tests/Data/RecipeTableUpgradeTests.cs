using CalorieTracker.Core.Data;
using Microsoft.Extensions.Logging.Testing;
using SQLite;

namespace CalorieTracker.Core.Tests.Data;

/// <summary>Step 21 over a database built by the version before it (schema 20).</summary>
public class RecipeTableUpgradeTests
{
    private const string RecipeColumns = "SELECT name || ':' || type || ':' || \"notnull\" || ':' || pk FROM pragma_table_info('Recipe') ORDER BY cid";
    private const string IngredientColumns = "SELECT name || ':' || type || ':' || \"notnull\" || ':' || pk FROM pragma_table_info('RecipeIngredient') ORDER BY cid";

    private string databasePath = "";
    private SQLiteAsyncConnection connection = null!;

    [SetUp]
    public void SetUp()
    {
        databasePath = TempDatabase.NewPath();
        connection = new SQLiteAsyncConnection(databasePath);
    }

    [TearDown]
    public async Task TearDown()
    {
        await connection.CloseAsync();
        File.Delete(databasePath);
    }

    private async Task BuildVersion20()
    {
        await connection.CreateTableAsync<Food>();
        await connection.CreateTableAsync<SeedVersion>();
        await connection.CreateTableAsync<AppSettings>();
        await connection.CreateTableAsync<DiaryEntry>();
        await connection.CreateTableAsync<Serving>();
        await connection.CreateTableAsync<Barcode>();
        await connection.CreateTableAsync<Favourite>();
        await connection.CreateTableAsync<TargetHistory>();
        await connection.InsertAsync(new Food { Source = FoodSource.CoFID, SourceId = "x", Name = "Zebra pie", SearchText = "zebra pie" });
        await connection.InsertAsync(new DiaryEntry { Date = "2031-07-19", Meal = Meal.Lunch, FoodId = 1, Amount = 10 });
        await connection.InsertAsync(new Favourite { FoodId = 1, CreatedAt = DateTimeOffset.UnixEpoch });
        await connection.InsertAsync(new AppSettings { DailyTargetKcal = 2100 });

        await connection.ExecuteAsync("PRAGMA user_version = 20");
        await connection.CloseAsync();
        connection = new SQLiteAsyncConnection(databasePath);
    }

    private Task Initialize() =>
        new DatabaseInitializer(connection, SchemaSteps.All(), new FakeLogger<DatabaseInitializer>()).InitializeAsync();

    [Test]
    public async Task Upgrade_CreatesTheEmptyTables_KeepsFoodsDiaryAndFavourites_AndSetsVersion21()
    {
        await BuildVersion20();

        await Initialize();

        Assert.Multiple(async () =>
        {
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Recipe"), Is.Zero);
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM RecipeIngredient"), Is.Zero);
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Food"), Is.EqualTo(1));
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM DiaryEntry"), Is.EqualTo(1));
            Assert.That(await connection.ExecuteScalarAsync<int>("SELECT COUNT(*) FROM Favourite"), Is.EqualTo(1));
            Assert.That(await connection.ExecuteScalarAsync<int>("PRAGMA user_version"), Is.EqualTo(21));
        });
    }

    [Test]
    public async Task Upgrade_AndANewInstall_GiveTheSameTables()
    {
        await BuildVersion20();
        await Initialize();
        var upgradedRecipe = await connection.QueryScalarsAsync<string>(RecipeColumns);
        var upgradedIngredients = await connection.QueryScalarsAsync<string>(IngredientColumns);
        await connection.CloseAsync();
        File.Delete(databasePath);
        connection = new SQLiteAsyncConnection(databasePath);

        await Initialize();

        Assert.Multiple(async () =>
        {
            Assert.That(await connection.QueryScalarsAsync<string>(RecipeColumns), Is.EqualTo(upgradedRecipe));
            Assert.That(await connection.QueryScalarsAsync<string>(IngredientColumns), Is.EqualTo(upgradedIngredients));
        });
    }

    [Test]
    public async Task Apply_Twice_KeepsTheTablesAndTheirRows()
    {
        await BuildVersion20();
        await Initialize();
        await connection.CloseAsync();
        var db = new SQLiteConnection(databasePath);
        try
        {
            new RecipeTableUpgrade().Apply(db);
            db.Execute("INSERT INTO Food (Source, SourceId, Name, SearchText, Unit, Type, Kcal, ProteinG, CarbsG, FatG) VALUES (2, 'recipe-1', 'Simple cake', 'simple cake', 0, 1, 300, 4, 50, 10)");
            db.Execute("INSERT INTO Recipe (RecipeFoodId, FinalWeightGrams) VALUES (2, 850)");
            db.Execute("INSERT INTO RecipeIngredient (RecipeFoodId, IngredientFoodId, Amount) VALUES (2, 1, 200)");

            Assert.DoesNotThrow(() => new RecipeTableUpgrade().Apply(db));
            Assert.That(db.ExecuteScalar<int>("SELECT COUNT(*) FROM Recipe"), Is.EqualTo(1));
            Assert.That(db.ExecuteScalar<int>("SELECT COUNT(*) FROM RecipeIngredient"), Is.EqualTo(1));
        }
        finally
        {
            db.Close();
        }
    }
}
