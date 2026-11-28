namespace WinClose.Tests;

public class DurationParsingTests
{
    [Theory]
    [InlineData("90", 0, 1, 30, 0)]        // sama liczba = minuty
    [InlineData("45m", 0, 0, 45, 0)]
    [InlineData("45min", 0, 0, 45, 0)]
    [InlineData("2h", 0, 2, 0, 0)]
    [InlineData("1h30m", 0, 1, 30, 0)]
    [InlineData("1d2h", 1, 2, 0, 0)]
    [InlineData("90s", 0, 0, 1, 30)]
    [InlineData("1:30", 0, 1, 30, 0)]      // h:mm
    [InlineData("  2H  ", 0, 2, 0, 0)]     // spacje i wielkie litery
    [InlineData("0", 0, 0, 0, 0)]
    public void Parses_valid_durations(string input, int d, int h, int m, int s)
    {
        Assert.Equal(new TimeSpan(d, h, m, s), CommandLine.ParseDuration(input));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("abc")]
    [InlineData("-5")]
    [InlineData("1h-30m")]
    [InlineData("1:60")]                   // minuty spoza 0–59
    [InlineData("30m1h")]                  // zła kolejność jednostek
    [InlineData("1.5h")]
    public void Rejects_invalid_durations(string input)
    {
        Assert.Null(CommandLine.ParseDuration(input));
    }

    [Fact]
    public void Rejects_duration_above_shutdown_limit()
    {
        long tooLong = ShutdownService.MaxSeconds + 1L;
        Assert.Null(CommandLine.ParseDuration($"{tooLong}s"));
        Assert.NotNull(CommandLine.ParseDuration($"{ShutdownService.MaxSeconds}s"));
    }
}
