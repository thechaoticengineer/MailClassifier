using MailClassifier.Web.Configuration;
using MailClassifier.Web.Services;

namespace MailClassifier.Tests;

public class SampleEmailProviderTests
{
    private static readonly ISampleEmailProvider Provider = new SampleEmailProvider();

    [Fact]
    public void ProviderReturnsExactlyTwelveSamples()
    {
        Assert.Equal(12, Provider.GetSamples().Count);
    }

    [Fact]
    public void SampleIdsAreUnique()
    {
        var samples = Provider.GetSamples();

        Assert.Equal(samples.Count, samples.Select(sample => sample.Id).Distinct(StringComparer.Ordinal).Count());
    }

    [Fact]
    public void EveryCategoryHasAtLeastOneSample()
    {
        var samples = Provider.GetSamples();

        Assert.All(DefaultRules.CategoryIds, categoryId =>
            Assert.Contains(samples, sample => sample.Id.StartsWith(categoryId, StringComparison.Ordinal)));
    }

    [Fact]
    public void TwoSamplesAreBorderlineCases()
    {
        var borderline = Provider.GetSamples()
            .Where(sample => sample.Id.StartsWith("borderline-", StringComparison.Ordinal))
            .ToList();

        Assert.Equal(2, borderline.Count);
    }

    [Fact]
    public void EverySampleHasPolishLabelSubjectAndMultiSentenceBody()
    {
        Assert.All(Provider.GetSamples(), sample =>
        {
            Assert.False(string.IsNullOrWhiteSpace(sample.Id));
            Assert.False(string.IsNullOrWhiteSpace(sample.Label));
            Assert.False(string.IsNullOrWhiteSpace(sample.Subject));
            Assert.False(string.IsNullOrWhiteSpace(sample.Body));
            Assert.True(sample.Body.Length > 120, $"Sample {sample.Id} has a suspiciously short body.");
            Assert.True(
                sample.Body.Count(character => character == '.') >= 2,
                $"Sample {sample.Id} should contain several sentences.");
        });
    }

    [Fact]
    public void ProviderReturnsTheSameSamplesOnEveryCall()
    {
        Assert.Equal(
            Provider.GetSamples().Select(sample => sample.Id),
            Provider.GetSamples().Select(sample => sample.Id));
    }
}
