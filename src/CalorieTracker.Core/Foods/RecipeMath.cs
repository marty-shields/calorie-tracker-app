using CalorieTracker.Core.Data;

namespace CalorieTracker.Core.Foods;

/// <summary>One ingredient of a recipe: the food and the amount in the food's own unit (g or ml).</summary>
/// <param name="Amount">Grams or millilitres; millilitres count as 1 g in the computed total (plan §5), so a mixed recipe's weight is the sum of the amounts whatever the units.</param>
public readonly record struct RecipeIngredientLine(Food Food, double Amount);

/// <summary>A recipe's totals: the weight in use and the per-100 values, each rounded half away from zero to one decimal, as the app rounds elsewhere.</summary>
/// <param name="Weight">The final weight when one is set and above zero, else the sum of the ingredient amounts (millilitres counted as 1 g); zero when there are no ingredients.</param>
/// <param name="Kcal">Energy per 100 g of the weight in use.</param>
/// <param name="ProteinG">Protein per 100 g of the weight in use.</param>
/// <param name="CarbsG">Carbohydrate per 100 g of the weight in use.</param>
/// <param name="FatG">Fat per 100 g of the weight in use.</param>
/// <param name="FibreG">Fibre per 100 g, summed over the ingredients that carry one; null when none does.</param>
/// <param name="SugarsG">Sugars per 100 g, summed over the ingredients that carry one; null when none does.</param>
/// <param name="SaturatesG">Saturates per 100 g, summed over the ingredients that carry one; null when none does.</param>
/// <param name="SaltG">Salt per 100 g, summed over the ingredients that carry one; null when none does.</param>
public readonly record struct RecipeTotals(
    double Weight,
    double Kcal,
    double ProteinG,
    double CarbsG,
    double FatG,
    double? FibreG,
    double? SugarsG,
    double? SaturatesG,
    double? SaltG);

/// <summary>The recipe maths, pure so the editor can show live totals and the store can write the same numbers: each ingredient contributes its per-100 values scaled by its amount over 100 (exactly), and the totals divide by the weight in use.</summary>
public static class RecipeMath
{
    /// <summary>
    /// The recipe's totals from its ingredients and its optional final weight. The weight in use is the final weight when it is set and above zero, else the sum of the amounts with millilitres counted as 1 g;
    /// each per-100 value is the nutrient total over the weight in use, times 100, rounded half away from zero to one decimal. An optional nutrient sums the ingredients that carry one and is null when none does.
    /// With no ingredients, or nothing to divide by, every value is zero.
    /// </summary>
    public static RecipeTotals Totals(IReadOnlyList<RecipeIngredientLine> lines, double? finalWeightGrams)
    {
        var weight = finalWeightGrams is > 0 ? finalWeightGrams.Value : lines.Sum(line => line.Amount);
        var kcal = 0d;
        var protein = 0d;
        var carbs = 0d;
        var fat = 0d;
        double? fibre = null;
        double? sugars = null;
        double? saturates = null;
        double? salt = null;

        foreach (var line in lines)
        {
            var food = line.Food;
            var scale = line.Amount / 100d;
            kcal += food.Kcal * scale;
            protein += food.ProteinG * scale;
            carbs += food.CarbsG * scale;
            fat += food.FatG * scale;
            fibre = Sum(fibre, food.FibreG, scale);
            sugars = Sum(sugars, food.SugarsG, scale);
            saturates = Sum(saturates, food.SaturatesG, scale);
            salt = Sum(salt, food.SaltG, scale);
        }

        if (weight <= 0)
        {
            return new RecipeTotals(0, 0, 0, 0, 0, null, null, null, null);
        }

        return new RecipeTotals(
            Weight: weight,
            Kcal: Per100(kcal, weight),
            ProteinG: Per100(protein, weight),
            CarbsG: Per100(carbs, weight),
            FatG: Per100(fat, weight),
            FibreG: Per100(fibre, weight),
            SugarsG: Per100(sugars, weight),
            SaturatesG: Per100(saturates, weight),
            SaltG: Per100(salt, weight));
    }

    private static double? Sum(double? total, double? value, double scale) =>
        value is { } nutrient ? (total ?? 0) + nutrient * scale : total;

    private static double Per100(double total, double weight) =>
        Math.Round(total / weight * 100, 1, MidpointRounding.AwayFromZero);

    private static double? Per100(double? total, double weight) =>
        total is { } sum ? Math.Round(sum / weight * 100, 1, MidpointRounding.AwayFromZero) : null;
}
