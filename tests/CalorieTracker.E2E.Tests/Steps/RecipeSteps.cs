using CalorieTracker.E2E.Tests.Screens;
using Reqnroll;

namespace CalorieTracker.E2E.Tests.Steps;

/// <summary>Creating a recipe in the editor: the new-recipe button, the name, an ingredient and Save. The slice is logged through the existing Serving steps.</summary>
[Binding]
public sealed class RecipeSteps(RecipeEditorScreen editor, ServingScreen serving, WebView web)
{
    [When(@"^I tap the new recipe button$")]
    public void WhenITapTheNewRecipeButton() => web.Tap("new-recipe");

    [Then(@"^the recipe editor is titled ""(.*)""$")]
    public void ThenTheRecipeEditorIsTitled(string title)
    {
        editor.WaitUntilOpen();
        web.Eventually(editor.ScreenTitle, Is.EqualTo(title));
    }

    [When(@"^I type the recipe name ""(.*)""$")]
    public void WhenITypeTheRecipeName(string name) => editor.Type("recipe-name", name);

    [When(@"^I tap add ingredient$")]
    public void WhenITapAddIngredient() => editor.Tap("recipe-add-ingredient");

    [Then(@"^the recipe has an ingredient$")]
    public void ThenTheRecipeHasAnIngredient() =>
        web.Eventually(editor.Ingredients, Has.Count.GreaterThan(0), "the recipe has an ingredient");

    [When(@"^I tap Save on the recipe$")]
    public void WhenITapSaveOnTheRecipe() => editor.Tap("recipe-save");

    [Then(@"^Serving is open for the recipe$")]
    public void ThenServingIsOpenForTheRecipe() => serving.WaitUntilOpen();
}
