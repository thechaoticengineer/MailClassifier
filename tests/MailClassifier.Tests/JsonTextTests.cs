using MailClassifier.Web.Services;

namespace MailClassifier.Tests;

public class JsonTextTests
{
    [Fact]
    public void ParseableJsonIsIndented()
    {
        var formatted = JsonText.Format("""{"model":"kev-latest","answers":{"mail_type":{"choice":"invoice"}}}""");

        Assert.Contains("\n", formatted, StringComparison.Ordinal);
        Assert.Contains("  \"model\": \"kev-latest\"", formatted, StringComparison.Ordinal);
        Assert.Contains("\"choice\": \"invoice\"", formatted, StringComparison.Ordinal);
    }

    [Fact]
    public void UnicodeCharactersStayReadable()
    {
        var formatted = JsonText.Format("""{"instructions":"Assess urgency for café orders."}""");

        Assert.Contains("Assess urgency for café orders.", formatted, StringComparison.Ordinal);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void EmptyInputYieldsAnEmptyString(string? raw)
    {
        Assert.Equal(string.Empty, JsonText.Format(raw));
    }

    [Fact]
    public void AMalformedBodyIsReturnedUnchanged()
    {
        const string raw = "{\"model\": \"kev-latest\", \"answers\": ";

        Assert.Equal(raw, JsonText.Format(raw));
    }

    [Fact]
    public void APlainTextBodyIsReturnedUnchanged()
    {
        const string raw = "Internal Server Error";

        Assert.Equal(raw, JsonText.Format(raw));
    }

    [Fact]
    public void HtmlLikeContentStaysPlainTextAndIsNeverTurnedIntoMarkup()
    {
        const string raw = "<html><body><script>alert('xss')</script></body></html>";

        var formatted = JsonText.Format(raw);

        Assert.IsType<string>(formatted);
        Assert.Equal(raw, formatted);
    }

    [Fact]
    public void HtmlLikeContentInsideJsonIsKeptAsAStringValue()
    {
        var formatted = JsonText.Format("""{"detail":"<img src=x onerror=alert(1)>"}""");

        // The payload stays a JSON string value; Razor text nodes encode it when it is rendered.
        Assert.Contains("\"detail\": \"<img src=x onerror=alert(1)>\"", formatted, StringComparison.Ordinal);
    }

    [Fact]
    public void AnOversizedBodyIsCappedAndMarked()
    {
        var raw = new string('a', JsonText.MaxFormattedLength + 500);

        var formatted = JsonText.Format(raw);

        Assert.Equal(JsonText.MaxFormattedLength + JsonText.TruncationMarker.Length, formatted.Length);
        Assert.EndsWith(JsonText.TruncationMarker, formatted, StringComparison.Ordinal);
    }
}
