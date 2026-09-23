namespace MailClassifier.Tests;

public class SolutionSmokeTests
{
    [Fact]
    public void ProgramAssemblyIsMailClassifierWeb()
    {
        var programType = typeof(Program);
        Assert.NotNull(programType);
        Assert.Equal("MailClassifier.Web", programType.Assembly.GetName().Name);
    }
}
