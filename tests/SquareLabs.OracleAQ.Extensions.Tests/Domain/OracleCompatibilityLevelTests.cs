using SquareLabs.OracleAQ.Extensions.Domain.Enums;

namespace SquareLabs.OracleAQ.Extensions.Tests.Domain;

public class OracleCompatibilityLevelTests
{
    [Theory]
    [InlineData(OracleCompatibilityLevel.Oracle10g, true)]
    [InlineData(OracleCompatibilityLevel.Oracle11g, false)]
    [InlineData(OracleCompatibilityLevel.Oracle12c, false)]
    [InlineData(OracleCompatibilityLevel.Oracle18c, false)]
    [InlineData(OracleCompatibilityLevel.Oracle19c, false)]
    public void RequiresRawJsonPayload_DeveSerVerdadeiroApenasPara10g(OracleCompatibilityLevel level, bool expected)
        => level.RequiresRawJsonPayload().Should().Be(expected);
}
