using CalorieTracker.Core.Data;
using CalorieTracker.UI.Screens;

namespace CalorieTracker.UI.Stories.Stories.Screens;

/// <summary>Sample foods and ingredient rows for the recipe editor stories.</summary>
public static class RecipeEditorSamples
{
    /// <summary>The three ingredients of the sample cake: eggs and flour in grams, milk in millilitres.</summary>
    public static IReadOnlyList<Food> Ingredients { get; } =
    [
        new() { Id = 501, Name = "Eggs, hen, fresh", Unit = FoodUnit.Gram, Kcal = 127, ProteinG = 13, CarbsG = 0.7, FatG = 9 },
        new() { Id = 502, Name = "Flour, plain (wheat)", Unit = FoodUnit.Gram, Kcal = 341, ProteinG = 10, CarbsG = 70, FatG = 1.5 },
        new() { Id = 503, Name = "Milk, semi-skimmed", Unit = FoodUnit.Millilitre, Kcal = 47, ProteinG = 3.5, CarbsG = 4.8, FatG = 1.7 },
    ];

    /// <summary>A new recipe with its three ingredients typed, no final weight yet: 100 g eggs, 250 g flour, 500 ml milk.</summary>
    public static IReadOnlyList<RecipeIngredientRow> Cake { get; } =
    [
        new(1, Ingredients[0], 100),
        new(2, Ingredients[1], 250),
        new(3, Ingredients[2], 500),
    ];

    /// <summary>The weighed cake after baking, in grams; set as the final weight it drives the per-100 g line.</summary>
    public static decimal? Weighed { get; } = 720;
}
