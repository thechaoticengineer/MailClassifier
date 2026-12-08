using System.Text.Encodings.Web;
using System.Text.Json;
using MailClassifier.Web.Configuration;
using MailClassifier.Web.Localization;
using MailClassifier.Web.Models;
using Microsoft.Extensions.Options;

namespace MailClassifier.Web.Services;

/// <summary>
/// Stores the editable rules in a local JSON file. Writes are atomic and loading reconciles the
/// file against the canonical identifiers, so a hand-edited file can never change the option set.
/// </summary>
public sealed class JsonFileRulesStore : IRulesStore
{
    private static readonly JsonSerializerOptions SerializerOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        PropertyNameCaseInsensitive = true,
        Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping,
    };

    private readonly string _filePath;
    private readonly string? _legacyFilePath;
    private readonly AppLanguage _language;
    private readonly ILogger<JsonFileRulesStore> _logger;

    public JsonFileRulesStore(
        IOptions<RulesOptions> options,
        string contentRootPath,
        ILogger<JsonFileRulesStore> logger,
        AppLanguage language = AppLanguage.English,
        string? legacyFilePath = null)
    {
        ArgumentNullException.ThrowIfNull(options);
        ArgumentException.ThrowIfNullOrWhiteSpace(contentRootPath);

        _logger = logger;
        _language = language;

        var configuredPath = options.Value.FilePath;
        if (string.IsNullOrWhiteSpace(configuredPath))
        {
            configuredPath = RulesOptions.DefaultFilePath;
        }

        _filePath = Path.GetFullPath(Path.Combine(contentRootPath, configuredPath));
        _legacyFilePath = legacyFilePath is null ? null : Path.GetFullPath(Path.Combine(contentRootPath, legacyFilePath));
    }

    /// <summary>Absolute path of the rules file, resolved once during construction.</summary>
    public string FilePath => _filePath;

    public async Task<ClassificationRules> LoadAsync(CancellationToken cancellationToken)
    {
        var path = File.Exists(_filePath) ? _filePath : _legacyFilePath;
        if (path is null || !File.Exists(path))
        {
            _logger.LogInformation(
                "Rules file {FilePath} not found, using the built-in default rules.",
                _filePath);
            return DefaultRules.Create(_language);
        }

        ClassificationRules? persisted;
        try
        {
            await using var stream = new FileStream(
                path,
                FileMode.Open,
                FileAccess.Read,
                FileShare.Read,
                bufferSize: 4096,
                useAsync: true);

            persisted = await JsonSerializer
                .DeserializeAsync<ClassificationRules>(stream, SerializerOptions, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (Exception exception) when (exception is JsonException or IOException or UnauthorizedAccessException or NotSupportedException)
        {
            // The message is logged without any file content so that edited rule texts stay out of the log.
            _logger.LogWarning(
                "Rules file {FilePath} could not be read ({Reason}), using the built-in default rules.",
                path,
                exception.GetType().Name);
            return DefaultRules.Create(_language);
        }

        return Reconcile(persisted);
    }

    public async Task SaveAsync(ClassificationRules rules, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(rules);

        // Only canonical identifiers and order ever reach the file.
        var toPersist = Reconcile(rules);

        var directory = Path.GetDirectoryName(_filePath);
        if (!string.IsNullOrEmpty(directory))
        {
            Directory.CreateDirectory(directory);
        }

        // Write to a uniquely named file in the destination directory and then replace the target,
        // so an interrupted write can never leave a truncated rules file behind.
        var temporaryPath = _filePath + "." + Guid.NewGuid().ToString("n") + ".tmp";
        try
        {
            await using (var stream = new FileStream(
                temporaryPath,
                FileMode.CreateNew,
                FileAccess.Write,
                FileShare.None,
                bufferSize: 4096,
                useAsync: true))
            {
                await JsonSerializer
                    .SerializeAsync(stream, toPersist, SerializerOptions, cancellationToken)
                    .ConfigureAwait(false);
                await stream.FlushAsync(cancellationToken).ConfigureAwait(false);
            }

            File.Move(temporaryPath, _filePath, overwrite: true);
        }
        catch
        {
            TryDeleteTemporaryFile(temporaryPath);
            throw;
        }
    }

    /// <summary>
    /// Projects the editable fields of the persisted rules onto the canonical entries. Unknown
    /// identifiers are dropped, missing ones come back from the defaults and the order is fixed.
    /// </summary>
    private ClassificationRules Reconcile(ClassificationRules? persisted)
    {
        var reconciled = DefaultRules.Create(_language);
        if (persisted is null)
        {
            return reconciled;
        }

        if (!string.IsNullOrWhiteSpace(persisted.MailTypeInstructions))
        {
            reconciled.MailTypeInstructions = persisted.MailTypeInstructions;
        }

        if (!string.IsNullOrWhiteSpace(persisted.UrgencyInstructions))
        {
            reconciled.UrgencyInstructions = persisted.UrgencyInstructions;
        }

        // A hand-edited file may contain an explicit null instead of a list or of an entry.
        var persistedCategories = NonNullEntries(persisted.Categories);
        var persistedLevels = NonNullEntries(persisted.UrgencyLevels);

        foreach (var category in reconciled.Categories)
        {
            var source = persistedCategories
                .FirstOrDefault(candidate => string.Equals(candidate.Id, category.Id, StringComparison.Ordinal));
            if (source is null)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(source.DisplayName))
            {
                category.DisplayName = source.DisplayName;
            }

            if (!string.IsNullOrWhiteSpace(source.Description))
            {
                category.Description = source.Description;
            }
        }

        foreach (var level in reconciled.UrgencyLevels)
        {
            var source = persistedLevels
                .FirstOrDefault(candidate => string.Equals(candidate.Id, level.Id, StringComparison.Ordinal));
            if (source is null)
            {
                continue;
            }

            if (!string.IsNullOrWhiteSpace(source.DisplayName))
            {
                level.DisplayName = source.DisplayName;
            }

            if (!string.IsNullOrWhiteSpace(source.Description))
            {
                level.Description = source.Description;
            }
        }

        return reconciled;
    }

    private static IReadOnlyList<TEntry> NonNullEntries<TEntry>(List<TEntry>? entries)
        where TEntry : class =>
        entries is null
            ? []
            : entries.Where(entry => entry is not null).ToList();

    private void TryDeleteTemporaryFile(string temporaryPath)
    {
        try
        {
            File.Delete(temporaryPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            _logger.LogWarning(
                "Temporary rules file {TemporaryPath} could not be removed ({Reason}).",
                temporaryPath,
                exception.GetType().Name);
        }
    }
}
