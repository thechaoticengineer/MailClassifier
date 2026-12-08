using MailClassifier.Web.Configuration;

namespace MailClassifier.Tests;

public class DefaultRulesTests
{
    private static readonly string[] ExpectedCategoryIds =
    [
        "invoice",
        "payment",
        "order",
        "delivery",
        "complaint",
        "refund",
        "access",
        "incident",
        "meeting",
        "other",
    ];

    private static readonly string[] ExpectedUrgencyIds = ["low", "normal", "high", "critical"];

    [Fact]
    public void CanonicalCategoryIdsAreTheTenExpectedOnesInOrder()
    {
        Assert.Equal(ExpectedCategoryIds, DefaultRules.CategoryIds);
    }

    [Fact]
    public void CanonicalUrgencyIdsAreTheFourExpectedOnesInOrder()
    {
        Assert.Equal(ExpectedUrgencyIds, DefaultRules.UrgencyIds);
    }

    [Fact]
    public void DefaultsContainTheTenCategoriesInOrderWithEnglishTexts()
    {
        var rules = DefaultRules.Create();

        Assert.Equal(ExpectedCategoryIds, rules.Categories.Select(category => category.Id));
        Assert.All(rules.Categories, category =>
        {
            Assert.False(string.IsNullOrWhiteSpace(category.DisplayName));
            Assert.False(string.IsNullOrWhiteSpace(category.Description));
        });
    }

    [Fact]
    public void DefaultsContainTheFourUrgencyLevelsInOrderWithEnglishTexts()
    {
        var rules = DefaultRules.Create();

        Assert.Equal(ExpectedUrgencyIds, rules.UrgencyLevels.Select(level => level.Id));
        Assert.All(rules.UrgencyLevels, level =>
        {
            Assert.False(string.IsNullOrWhiteSpace(level.DisplayName));
            Assert.False(string.IsNullOrWhiteSpace(level.Description));
        });
    }

    [Fact]
    public void DefaultCategoryDisplayNamesAreEnglish()
    {
        var rules = DefaultRules.Create();

        Assert.Equal("Invoices", rules.Categories.Single(category => category.Id == "invoice").DisplayName);
        Assert.Equal("Payments", rules.Categories.Single(category => category.Id == "payment").DisplayName);
        Assert.Equal("Orders", rules.Categories.Single(category => category.Id == "order").DisplayName);
        Assert.Equal("Deliveries", rules.Categories.Single(category => category.Id == "delivery").DisplayName);
        Assert.Equal("Complaints", rules.Categories.Single(category => category.Id == "complaint").DisplayName);
        Assert.Equal("Refunds", rules.Categories.Single(category => category.Id == "refund").DisplayName);
        Assert.Equal("Access", rules.Categories.Single(category => category.Id == "access").DisplayName);
        Assert.Equal("Incidents", rules.Categories.Single(category => category.Id == "incident").DisplayName);
        Assert.Equal("Meetings", rules.Categories.Single(category => category.Id == "meeting").DisplayName);
        Assert.Equal("Other", rules.Categories.Single(category => category.Id == "other").DisplayName);
    }

    [Fact]
    public void DefaultUrgencyDisplayNamesAreEnglish()
    {
        var rules = DefaultRules.Create();

        Assert.Equal("Low", rules.UrgencyLevels.Single(level => level.Id == "low").DisplayName);
        Assert.Equal("Normal", rules.UrgencyLevels.Single(level => level.Id == "normal").DisplayName);
        Assert.Equal("High", rules.UrgencyLevels.Single(level => level.Id == "high").DisplayName);
        Assert.Equal("Critical", rules.UrgencyLevels.Single(level => level.Id == "critical").DisplayName);
    }

    [Fact]
    public void DefaultInstructionsAreNonEmptyAndStandalone()
    {
        var rules = DefaultRules.Create();

        Assert.False(string.IsNullOrWhiteSpace(rules.MailTypeInstructions));
        Assert.False(string.IsNullOrWhiteSpace(rules.UrgencyInstructions));

        // Neither question sees the other answer, so neither instruction may point at it.
        Assert.DoesNotContain("mail_type", rules.UrgencyInstructions, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("urgency answer", rules.MailTypeInstructions, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UrgencyInstructionsExplainConsequencesAndIgnoreTheWordUrgent()
    {
        var rules = DefaultRules.Create();

        Assert.Contains("URGENT", rules.UrgencyInstructions, StringComparison.Ordinal);
        Assert.Contains("when action is due", rules.UrgencyInstructions, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("normal", rules.UrgencyInstructions, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateReturnsIndependentInstances()
    {
        var first = DefaultRules.Create();
        var second = DefaultRules.Create();

        first.Categories[0].DisplayName = "Changed";
        first.MailTypeInstructions = "Changed instructions";

        Assert.Equal("Invoices", second.Categories[0].DisplayName);
        Assert.NotEqual("Changed instructions", second.MailTypeInstructions);
    }

    [Fact]
    public void DefaultsPassValidation()
    {
        Assert.Empty(DefaultRules.Create().Validate());
    }

    [Fact]
    public void ValidateReportsEmptyTextsAndBrokenIdSet()
    {
        var rules = DefaultRules.Create();
        rules.MailTypeInstructions = "   ";
        rules.Categories[0].Description = string.Empty;
        rules.Categories.RemoveAt(9);

        var errors = rules.Validate();

        Assert.NotEmpty(errors);
        Assert.Contains(errors, error => error.Contains("Category instructions", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("The 'invoice' category", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("The category list", StringComparison.Ordinal));
    }

    [Fact]
    public void CloneIsADeepCopy()
    {
        var rules = DefaultRules.Create();
        var clone = rules.Clone();

        clone.Categories[0].DisplayName = "Changed";
        clone.UrgencyLevels[0].Description = "Changed";
        clone.UrgencyInstructions = "Changed instructions";

        Assert.Equal("Invoices", rules.Categories[0].DisplayName);
        Assert.NotEqual("Changed", rules.UrgencyLevels[0].Description);
        Assert.NotEqual("Changed instructions", rules.UrgencyInstructions);
    }
}
