Feature: Dashboard
  Today (the DashboardPage in code) is the day diary: a date strip, a compact card with the day's calories and macros, and four meals each with a +. A meal's + adds a food to that meal. A fresh install has no target and nothing logged.
  Every meal (Breakfast, Lunch, Dinner and Snacks) folds to one line, or opens again, when its header is tapped. Every meal starts folded, on Today and on a past or future day alike; there is no time-of-day default. There is no Now chip or start time. Fold state is not stored: leaving Today or changing day applies the defaults again. The scenarios pin the Debug app's clock with "the app clock reads" (src/CalorieTracker.App/Diagnostics/E2EClockSeam.cs) where the meal Add picks depends on the time; the @today tag keeps scenarios that log today away from midnight.

  Scenario: First run shows nothing logged and a + on each meal
    Given I am on the Dashboard
    Then the Dashboard shows "Nothing logged today"
    And every meal has a + button

  Scenario: A food added through a meal's + shows under that meal and updates the totals
    Given I am on the Dashboard
    And I have opened search to add to Lunch
    And I have searched for "oat"
    And I have opened the first result
    When I tap Add
    Then I am on the Dashboard
    And Lunch lists 1 entry with a kcal total
    And the other meals list no entries
    And the calories eaten are above 0
    And the Dashboard no longer says nothing is logged

  Scenario: With no target the ring shows the calories eaten
    Given I am on the Dashboard
    Then the ring is captioned "kcal eaten"
    And the Dashboard says "No target set"
    When I tap Set a target
    Then I am on Settings

  Scenario: The date strip changes the day and a future day looks like any other
    Given I am on the Dashboard
    When I tap the next day
    Then the date strip says "Tomorrow"
    And the Dashboard shows "Nothing logged this day"
    And every meal has a + button
    When I tap the date strip label
    Then the date strip says "Today"
    And the Dashboard shows "Nothing logged today"

  Scenario: Every meal starts folded on Today and opens on tap
    Given I am on the Dashboard
    Then every meal is folded
    And no meal is marked Now or shows a start time
    When I tap the Lunch header
    Then Lunch is open
    When I tap the Lunch header
    Then Lunch is folded to one line saying "Nothing logged"

  @today
  Scenario Outline: A meal with an entry folds and opens when its header is tapped
    Given I am on the Dashboard
    And I have added 100 g of the first food found by "oat" to <meal>
    Then <meal> is folded to one line with 1 item and its kcal
    When I tap the <meal> header
    Then <meal> is open with its entry shown
    When I tap the <meal> header
    Then <meal> is folded to one line with 1 item and its kcal

    Examples:
      | meal   |
      | Lunch  |
      | Snacks |

  @today
  Scenario: An open meal on Today is folded again after leaving Today
    Given I am on the Dashboard
    And I have added 100 g of the first food found by "oat" to Lunch
    When I tap the Lunch header
    Then Lunch is open with its entry shown
    When I leave Today and come back
    Then Lunch is folded to one line with 1 item and its kcal

  @today
  Scenario: After adding to a meal from search, Today opens with that meal's default fold
    Given I am on the Dashboard
    When I tap the Breakfast header
    Then Breakfast is open
    When I tap + on Breakfast
    And I search for "oat"
    And I open the first result
    And I tap Add
    Then I am on the Dashboard
    And Breakfast is folded to one line with 1 item and its kcal

  Scenario Outline: On any other day every meal starts folded and opens on tap
    Given I am on the Dashboard
    When I tap the <day> day
    Then the date strip says "<label>"
    And the Dashboard shows "Nothing logged this day"
    And every meal is folded
    And no meal is marked Now or shows a start time
    When I tap the Dinner header
    Then Dinner is open
    When I tap the Dinner header
    Then Dinner is folded to one line saying "Nothing logged"

    Examples:
      | day      | label     |
      | next     | Tomorrow  |
      | previous | Yesterday |
