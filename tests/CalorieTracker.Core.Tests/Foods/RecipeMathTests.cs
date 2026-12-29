using CalorieTracker.Core.Data;
using CalorieTracker.Core.Foods;

namespace CalorieTracker.Core.Tests.Foods;

/// <summary>The recipe maths: per-100 values derived from ingredient amounts, the final-weight override, millilitres counted as grams, and the rounding the app uses everywhere.</summary>
public class RecipeMathTests
{
    private static Food Food(double kcal, double protein, double carbs, double fat, double? fibre = null, double? sugars = null, double? saturates = null, double? salt = null) =>
        new()
        {
            Source = FoodSource.CoFID,
            SourceId = "x",
            Name = "ingredient",
            SearchText = "ingredient",
            Unit = FoodUnit.Gram,
            Type = FoodType.Food,
            Kcal = kcal,
            ProteinG = protein,
            CarbsG = carbs,
            FatG = fat,
            FibreG = fibre,
            SugarsG = sugars,
            SaturatesG = saturates,
            SaltG = salt,
        };

    [Test]
    public void Totals_DerivesThePer100ValuesFromTheIngredientAmounts()
    {
        // 80 g oats (379/13/60/7 per 100) and 200 ml milk (47/3.3/5/1.5 per 100): 280 g in use.
        var lines = new[]
        {
            new RecipeIngredientLine(Food(379, 13, 60, 7), 80),
            new RecipeIngredientLine(Food(47, 3.3, 5, 1.5), 200),
        };

        var totals = RecipeMath.Totals(lines, null);

        Assert.Multiple(() =>
        {
            Assert.That(totals.Weight, Is.EqualTo(280));
            Assert.That(totals.Kcal, Is.EqualTo(141.9));
            Assert.That(totals.ProteinG, Is.EqualTo(6.1));
            Assert.That(totals.CarbsG, Is.EqualTo(20.7));
            Assert.That(totals.FatG, Is.EqualTo(3.1));
        });
    }

    [Test]
    public void Totals_MillilitresCountAsGramsInTheWeight()
    {
        // Only millilitres: 200 ml + 100 ml count as 300 g, and the per-100 values divide by that weight.
        var lines = new[]
        {
            new RecipeIngredientLine(Food(50, 3, 5, 1), 200),
            new RecipeIngredientLine(Food(10, 0, 0, 0), 100),
        };

        var totals = RecipeMath.Totals(lines, null);

        Assert.Multiple(() =>
        {
            Assert.That(totals.Weight, Is.EqualTo(300));
            Assert.That(totals.Kcal, Is.EqualTo(36.7));
        });
    }

    [Test]
    public void Totals_AFinalWeightReplacesTheComputedWeight()
    {
        var lines = new[]
        {
            new RecipeIngredientLine(Food(379, 13, 60, 7), 80),
            new RecipeIngredientLine(Food(47, 3.3, 5, 1.5), 200),
        };

        var totals = RecipeMath.Totals(lines, 500);

        Assert.Multiple(() =>
        {
            Assert.That(totals.Weight, Is.EqualTo(500));
            // The same 397.2 kcal over 500 g instead of 280 g.
            Assert.That(totals.Kcal, Is.EqualTo(79.4));
        });
    }

    [Test]
    public void Totals_AFinalWeightOfZeroOrLess_FallsBackToTheIngredientSum()
    {
        var lines = new[] { new RecipeIngredientLine(Food(100, 0, 0, 0), 150) };

        var totals = RecipeMath.Totals(lines, 0);

        Assert.Multiple(() =>
        {
            Assert.That(totals.Weight, Is.EqualTo(150));
            Assert.That(totals.Kcal, Is.EqualTo(100));
        });
    }

    [Test]
    public void Totals_RoundsHalfAwayFromZeroToOneDecimal()
    {
        // 12.25 per 100 rounds to 12.3 (away from zero); banker's rounding would give 12.2.
        var lines = new[] { new RecipeIngredientLine(Food(12.25, 0, 0, 0), 100) };

        var totals = RecipeMath.Totals(lines, null);

        Assert.That(totals.Kcal, Is.EqualTo(12.3));
    }

    [Test]
    public void Totals_OptionalNutrients_SumTheIngredientsThatCarryThemAndStayNullWhenNoneDoes()
    {
        var lines = new[]
        {
            new RecipeIngredientLine(Food(100, 0, 0, 0, fibre: 10, sugars: 5), 100),
            new RecipeIngredientLine(Food(100, 0, 0, 0, fibre: 4), 100),
        };

        var withSome = RecipeMath.Totals(lines, null);
        var withoutAny = RecipeMath.Totals([new RecipeIngredientLine(Food(100, 0, 0, 0), 100)], null);

        Assert.Multiple(() =>
        {
            Assert.That(withSome.FibreG, Is.EqualTo(7));
            Assert.That(withSome.SugarsG, Is.EqualTo(2.5));
            Assert.That(withSome.SaturatesG, Is.Null);
            Assert.That(withoutAny.FibreG, Is.Null);
            Assert.That(withoutAny.SugarsG, Is.Null);
        });
    }

    [Test]
    public void Totals_NoIngredients_GivesZeroAndNulls()
    {
        var totals = RecipeMath.Totals([], null);

        Assert.Multiple(() =>
        {
            Assert.That(totals.Weight, Is.Zero);
            Assert.That(totals.Kcal, Is.Zero);
            Assert.That(totals.ProteinG, Is.Zero);
            Assert.That(totals.CarbsG, Is.Zero);
            Assert.That(totals.FatG, Is.Zero);
            Assert.That(totals.FibreG, Is.Null);
        });
    }
}
