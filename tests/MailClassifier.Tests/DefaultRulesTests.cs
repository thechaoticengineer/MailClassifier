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
    public void DefaultsContainTheTenCategoriesInOrderWithPolishTexts()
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
    public void DefaultsContainTheFourUrgencyLevelsInOrderWithPolishTexts()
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
    public void DefaultCategoryDisplayNamesArePolish()
    {
        var rules = DefaultRules.Create();

        Assert.Equal("Faktury", rules.Categories.Single(category => category.Id == "invoice").DisplayName);
        Assert.Equal("Płatności", rules.Categories.Single(category => category.Id == "payment").DisplayName);
        Assert.Equal("Zamówienia", rules.Categories.Single(category => category.Id == "order").DisplayName);
        Assert.Equal("Dostawy", rules.Categories.Single(category => category.Id == "delivery").DisplayName);
        Assert.Equal("Reklamacje", rules.Categories.Single(category => category.Id == "complaint").DisplayName);
        Assert.Equal("Zwrot pieniędzy", rules.Categories.Single(category => category.Id == "refund").DisplayName);
        Assert.Equal("Dostępy", rules.Categories.Single(category => category.Id == "access").DisplayName);
        Assert.Equal("Awarie", rules.Categories.Single(category => category.Id == "incident").DisplayName);
        Assert.Equal("Spotkania", rules.Categories.Single(category => category.Id == "meeting").DisplayName);
        Assert.Equal("Inne", rules.Categories.Single(category => category.Id == "other").DisplayName);
    }

    [Fact]
    public void DefaultUrgencyDisplayNamesArePolish()
    {
        var rules = DefaultRules.Create();

        Assert.Equal("Niska", rules.UrgencyLevels.Single(level => level.Id == "low").DisplayName);
        Assert.Equal("Normalna", rules.UrgencyLevels.Single(level => level.Id == "normal").DisplayName);
        Assert.Equal("Wysoka", rules.UrgencyLevels.Single(level => level.Id == "high").DisplayName);
        Assert.Equal("Krytyczna", rules.UrgencyLevels.Single(level => level.Id == "critical").DisplayName);
    }

    [Fact]
    public void DefaultInstructionsAreNonEmptyAndStandalone()
    {
        var rules = DefaultRules.Create();

        Assert.False(string.IsNullOrWhiteSpace(rules.MailTypeInstructions));
        Assert.False(string.IsNullOrWhiteSpace(rules.UrgencyInstructions));

        // Neither question sees the other answer, so neither instruction may point at it.
        Assert.DoesNotContain("mail_type", rules.UrgencyInstructions, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("urgency", rules.MailTypeInstructions, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void UrgencyInstructionsExplainConsequencesAndRejectTheWordPilne()
    {
        var rules = DefaultRules.Create();

        Assert.Contains("PILNE", rules.UrgencyInstructions, StringComparison.Ordinal);
        Assert.Contains("termin", rules.UrgencyInstructions, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("normal", rules.UrgencyInstructions, StringComparison.Ordinal);
    }

    [Fact]
    public void CreateReturnsIndependentInstances()
    {
        var first = DefaultRules.Create();
        var second = DefaultRules.Create();

        first.Categories[0].DisplayName = "Zmienione";
        first.MailTypeInstructions = "Zmieniona instrukcja";

        Assert.Equal("Faktury", second.Categories[0].DisplayName);
        Assert.NotEqual("Zmieniona instrukcja", second.MailTypeInstructions);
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
        Assert.Contains(errors, error => error.Contains("Instrukcja rozpoznawania typu", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("Kategoria „invoice”", StringComparison.Ordinal));
        Assert.Contains(errors, error => error.Contains("Lista kategorii", StringComparison.Ordinal));
    }

    [Fact]
    public void CloneIsADeepCopy()
    {
        var rules = DefaultRules.Create();
        var clone = rules.Clone();

        clone.Categories[0].DisplayName = "Zmienione";
        clone.UrgencyLevels[0].Description = "Zmienione";
        clone.UrgencyInstructions = "Zmieniona instrukcja";

        Assert.Equal("Faktury", rules.Categories[0].DisplayName);
        Assert.NotEqual("Zmienione", rules.UrgencyLevels[0].Description);
        Assert.NotEqual("Zmieniona instrukcja", rules.UrgencyInstructions);
    }
}
