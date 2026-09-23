using MailClassifier.Web.Models;

namespace MailClassifier.Web.Services;

/// <summary>Supplies the built-in synthetic sample emails for the form.</summary>
public interface ISampleEmailProvider
{
    IReadOnlyList<SampleEmail> GetSamples();
}
