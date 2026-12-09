using SportMatch.API.Exceptions;

namespace SportMatch.API.Tests.Unit.Extensions;

public class SportFieldDataExceptionTests
{
    [Fact]
    public void Constructor_MessageOnly_HasNoInnerException()
    {
        var exception = new SportFieldDataException("sportfields.json contains no sport fields.");

        Assert.Equal("sportfields.json contains no sport fields.", exception.Message);
        Assert.Null(exception.InnerException);
    }

    [Fact]
    public void Constructor_WithInnerException_KeepsInnerException()
    {
        var inner = new FileNotFoundException("missing");

        var exception = new SportFieldDataException("sportfields.json was not found.", inner);

        Assert.Same(inner, exception.InnerException);
    }
}
