Feature: Create a recipe and log a slice of it
  A recipe is built from foods the person already has; saving it opens Serving for the new recipe, where a slice is logged through the existing Add-your-own-serving. The clock is pinned to midday so the meal the recipe save guesses is Lunch.

  @today
  Scenario: Create a recipe and log a slice of it
    Given I am on the Dashboard
    And the app clock reads 12:00
    When I tap the new recipe button
    Then the recipe editor is titled "New recipe"
    When I type the recipe name "Simple cake"
    And I tap add ingredient
    And I search for "oat"
    And I open the first result
    Then the recipe has an ingredient
    When I tap Save on the recipe
    Then Serving is open for the recipe
    When I add my own serving "slice" of "106"
    Then Serving shows the serving "slice"
    When I tap Add
    Then the snackbar says it was added to Lunch with the action "Undo"