using CalorieTracker.Core.Data;

namespace CalorieTracker.UI.Screens;

/// <summary>One ingredient row of the recipe being built: the picked food and the amount in that food's own unit (g or ml), with a line id that names the row's controls.</summary>
/// <param name="Amount">Grams or millilitres; null until the person types one. Millilitres count as 1 g in the totals (plan §5).</param>
public sealed record RecipeIngredientRow(int LineId, Food Food, decimal? Amount);

/// <summary>An amount typed into an ingredient row, named by its line id so the editor updates the right row.</summary>
public readonly record struct IngredientEdit(int LineId, decimal? Amount);

/// <summary>
/// The recipe editor's working copy, held here so it survives the trip to /foods in pick mode and back: the editor stores every change before it opens the picker and reads the copy back when it returns.
/// It is keyed by the food id being edited, so opening a different recipe starts a fresh copy, and the editor clears it when it saves, deletes or discards.
/// </summary>
public sealed class RecipeEditorDraft
{
    private readonly List<RecipeIngredientRow> ingredients = [];
    private int nextLineId = 1;

    /// <summary>The food id this copy edits, or null for a new recipe.</summary>
    public int? ForFoodId { get; private set; }

    public string Name { get; private set; } = "";

    public IReadOnlyList<RecipeIngredientRow> Ingredients => ingredients;

    /// <summary>The weighed final weight in grams, or null when the person has not weighed it.</summary>
    public decimal? FinalWeightGrams { get; private set; }

    /// <summary>True when there is something to lose: a name, an ingredient or a final weight.</summary>
    public bool HasContent => ingredients.Count > 0 || Name.Length > 0 || FinalWeightGrams is not null;

    /// <summary>Starts the copy for <paramref name="foodId"/>, clearing any copy left for a different recipe so two recipes never share a draft.</summary>
    public void Begin(int? foodId)
    {
        if (ForFoodId != foodId)
        {
            ForFoodId = foodId;
            ingredients.Clear();
            Name = "";
            FinalWeightGrams = null;
            nextLineId = 1;
        }
    }

    /// <summary>Stores the editor's current fields, as it does before opening the ingredient picker, and keeps the line ids past every stored one.</summary>
    public void Store(string name, IReadOnlyList<RecipeIngredientRow> rows, decimal? finalWeightGrams)
    {
        Name = name;
        ingredients.Clear();
        ingredients.AddRange(rows);
        FinalWeightGrams = finalWeightGrams;
        nextLineId = ingredients.Count == 0 ? 1 : ingredients.Max(row => row.LineId) + 1;
    }

    /// <summary>Adds a picked food as an ingredient with a fresh line id and an amount of 1, the picker's tap.</summary>
    public void AddIngredient(Food food) => ingredients.Add(new RecipeIngredientRow(nextLineId++, food, 1));

    /// <summary>Forgets the copy; the editor calls it when it saves, deletes or discards, so the next open starts fresh.</summary>
    public void Clear()
    {
        ForFoodId = null;
        ingredients.Clear();
        Name = "";
        FinalWeightGrams = null;
        nextLineId = 1;
    }
}
