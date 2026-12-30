using SQLite;

namespace CalorieTracker.Core.Data;

/// <summary>Step 21: creates the empty <c>RecipeIngredient</c> and <c>Recipe</c> tables (a recipe is a <c>Food</c> row of source CustomCreated, with its ingredient rows and its optional weighed final weight beside them). Foods, diary and favourites are untouched. Safe to run again.</summary>
internal sealed class RecipeTableUpgrade : ISchemaUpgrade
{
    public int Version => 21;

    public void Apply(SQLiteConnection db)
    {
        db.Execute("CREATE TABLE IF NOT EXISTS \"RecipeIngredient\" (\"Id\" integer primary key autoincrement not null, \"RecipeFoodId\" integer not null, \"IngredientFoodId\" integer not null, \"Amount\" float not null)");
        db.Execute("CREATE INDEX IF NOT EXISTS \"IX_RecipeIngredient_RecipeFoodId\" ON \"RecipeIngredient\" (\"RecipeFoodId\")");
        db.Execute("CREATE TABLE IF NOT EXISTS \"Recipe\" (\"RecipeFoodId\" integer primary key not null, \"FinalWeightGrams\" float)");
    }
}
