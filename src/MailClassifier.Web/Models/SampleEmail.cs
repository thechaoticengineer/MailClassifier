namespace MailClassifier.Web.Models;

/// <summary>
/// A synthetic sample email that can be loaded into the form. Samples are input only:
/// they never carry or replace a classification result.
/// </summary>
public sealed class SampleEmail
{
    public SampleEmail(string id, string label, string subject, string body)
    {
        Id = id;
        Label = label;
        Subject = subject;
        Body = body;
    }

    /// <summary>Technical identifier of the sample, English and lowercase.</summary>
    public string Id { get; }

    /// <summary>Polish label shown in the sample picker.</summary>
    public string Label { get; }

    /// <summary>Polish email subject.</summary>
    public string Subject { get; }

    /// <summary>Polish email body.</summary>
    public string Body { get; }
}
