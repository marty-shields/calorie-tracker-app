using System.Net;
using System.Text.Json;

namespace CalorieTracker.Core.Tests.Foods;

public class OnlineFoodSearchLiveApiTests
{
    [Test]
    [Category("LiveApi")]
    public async Task SearchApi_AcceptsTheCountryFilterAndReturnsMatchingCountries()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("OFF_LIVE_TESTS"), "1", StringComparison.Ordinal))
        {
            Assert.Ignore("Set OFF_LIVE_TESTS=1 to call the live Open Food Facts API.");
        }

        const string countryTag = "en:united-kingdom";
        const string query = $"milk countries:\"{countryTag}\"";
        using var client = CreateClient();

        using var response = await client.GetAsync(
            $"search?q={Uri.EscapeDataString(query)}&page_size=1&fields=code,countries");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var hits = document.RootElement.GetProperty("hits");
        Assert.That(hits.GetArrayLength(), Is.GreaterThan(0));
        var countries = hits[0].GetProperty("countries").EnumerateArray()
            .Select(country => country.GetString())
            .ToArray();
        Assert.That(countries, Does.Contain(countryTag));
    }

    [Test]
    [Category("LiveApi")]
    public async Task SearchApi_FindsTheNuggetsByBarcodeWithTheCountryFilter()
    {
        if (!string.Equals(Environment.GetEnvironmentVariable("OFF_LIVE_TESTS"), "1", StringComparison.Ordinal))
        {
            Assert.Ignore("Set OFF_LIVE_TESTS=1 to call the live Open Food Facts API.");
        }

        const string countryTag = "en:united-kingdom";
        const string barcode = "4088600198972";
        const string query = $"{barcode} countries:\"{countryTag}\"";
        using var client = CreateClient();
        using var response = await client.GetAsync(
            $"search?q={Uri.EscapeDataString(query)}&page_size=5&fields=code,countries");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK));

        using var document = await JsonDocument.ParseAsync(await response.Content.ReadAsStreamAsync());
        var hits = document.RootElement.GetProperty("hits").EnumerateArray();
        var product = hits.SingleOrDefault(hit => hit.GetProperty("code").GetString() == barcode);
        Assert.That(product.ValueKind, Is.EqualTo(JsonValueKind.Object));
        var countries = product.GetProperty("countries").EnumerateArray()
            .Select(country => country.GetString())
            .ToArray();
        Assert.That(countries, Does.Contain(countryTag));
    }

    private static HttpClient CreateClient()
    {
        var client = new HttpClient
        {
            BaseAddress = new Uri("https://search.openfoodfacts.org/"),
            Timeout = TimeSpan.FromSeconds(15),
        };
        client.DefaultRequestHeaders.UserAgent.ParseAdd("CalorieTracker.Core.Tests/1.0");
        return client;
    }
}
