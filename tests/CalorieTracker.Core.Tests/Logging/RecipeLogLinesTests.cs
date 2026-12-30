using System.Reflection;
using CalorieTracker.Core.Logging;
using Microsoft.Extensions.Logging;

namespace CalorieTracker.Core.Tests.Logging;

/// <summary>
/// The recipe log lines carry recipe and ingredient ids and counts only, never names or amounts.
/// The behaviour tests check each line's text; this test checks the shape, so a new parameter that could hold what a person typed (a string, a date, a double amount) fails here.
/// </summary>
public class RecipeLogLinesTests
{
    private static readonly CoreEvent[] RecipeLines =
    [
        CoreEvent.RecipeSaved,
        CoreEvent.RecipeDeleted,
        CoreEvent.RecipeRejected,
        CoreEvent.RecipeFoodNotFound,
        CoreEvent.RecipeFailed,
        CoreEvent.RecipeRecomputed,
    ];

    [Test]
    public void EveryRecipeLogLine_TakesOnlyCountsIdsFlagsAndStatuses()
    {
        var declared = typeof(CoreEvent).Assembly.GetTypes()
            .SelectMany(t => t.GetMethods(BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly))
            .Select(m => (Method: m, Attribute: m.GetCustomAttribute<LoggerMessageAttribute>()))
            .Where(x => x.Attribute is not null)
            .ToDictionary(x => (CoreEvent)x.Attribute!.EventId, x => x.Method);

        Assert.Multiple(() =>
        {
            foreach (var line in RecipeLines)
            {
                Assert.That(declared, Does.ContainKey(line), $"{line} has a logger message");
                var content = declared[line].GetParameters().Where(p => p.ParameterType != typeof(ILogger) && p.ParameterType != typeof(Exception));
                Assert.That(content.Select(p => p.ParameterType), Is.All.Matches<Type>(t => t == typeof(int) || t == typeof(bool) || t!.IsEnum), $"{line} takes counts, ids, flags and statuses only");
            }
        });
    }
}
