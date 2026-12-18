using CalorieTracker.Core.Data;

namespace CalorieTracker.UI.Navigation;

/// <summary>The Dashboard's route with the day to show, for screens that send a person back to Today.</summary>
public static class DashboardRoute
{
    /// <summary>The route that opens the Dashboard (<c>/</c>), with <c>?date=yyyy-MM-dd</c> when <paramref name="date"/> is set (null is today) and <c>meal=</c> when <paramref name="meal"/> is set, so the Dashboard opens that meal.</summary>
    public static string Url(DateOnly? date, Meal? meal = null)
    {
        var query = new List<string>();
        if (date is { } day)
        {
            query.Add($"date={RouteDate.ToText(day)}");
        }

        if (meal is { } open)
        {
            query.Add($"meal={open}");
        }

        return query.Count == 0 ? "/" : $"/?{string.Join('&', query)}";
    }
}
