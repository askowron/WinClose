using System.Reflection;

namespace WinClose.Tests;

public class LanguageTests
{
    public static TheoryData<string> AllCodes()
    {
        var data = new TheoryData<string>();
        foreach (var l in Languages.All) data.Add(l.Code);
        return data;
    }

    private static Lang Get(string code) => Languages.All.Single(l => l.Code == code);

    [Theory]
    [InlineData("en", "en-")]
    [InlineData("pl-PL", "pl-")]
    [InlineData("PL", "pl-")]
    [InlineData("de_AT", "de-")]
    [InlineData("zh-Hans-CN", "zh-")]
    [InlineData("ja", "ja-")]
    public void Find_matches_by_parent_language(string code, string expectedPrefix)
    {
        var lang = L.Find(code);
        Assert.NotNull(lang);
        Assert.StartsWith(expectedPrefix, lang!.Code, StringComparison.OrdinalIgnoreCase);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("  ")]
    [InlineData("xx")]
    [InlineData("eng")]
    public void Find_returns_null_for_unknown(string? code) => Assert.Null(L.Find(code));

    [Fact]
    public void Language_codes_are_unique_and_valid_cultures()
    {
        Assert.Equal(10, Languages.All.Length);
        Assert.Equal(Languages.All.Length, Languages.All.Select(l => l.Code.Split('-')[0]).Distinct().Count());
        foreach (var l in Languages.All)
            Assert.NotNull(l.Culture);
    }

    [Theory]
    [MemberData(nameof(AllCodes))]
    public void Every_text_is_filled_in(string code)
    {
        var lang = Get(code);
        int actions = Enum.GetValues<PowerAction>().Length;

        foreach (var p in typeof(Lang).GetProperties(BindingFlags.Public | BindingFlags.Instance))
        {
            var value = p.GetValue(lang);
            switch (value)
            {
                case string s:
                    Assert.False(string.IsNullOrWhiteSpace(s), $"{code}: {p.Name} is empty");
                    break;
                case string[] arr when p.Name == nameof(Lang.Modes):
                    Assert.Equal(2, arr.Length);
                    Assert.All(arr, s => Assert.False(string.IsNullOrWhiteSpace(s), $"{code}: {p.Name} has an empty item"));
                    break;
                case string[] arr:
                    Assert.True(arr.Length == actions, $"{code}: {p.Name} has {arr.Length} items, expected {actions}");
                    Assert.All(arr, s => Assert.False(string.IsNullOrWhiteSpace(s), $"{code}: {p.Name} has an empty item"));
                    break;
            }
        }
    }

    [Theory]
    [MemberData(nameof(AllCodes))]
    public void Format_strings_have_a_placeholder(string code)
    {
        var lang = Get(code);
        Assert.Contains("{0}", lang.InFormat);
        Assert.Contains("{0}", lang.RecurringFmt);
        Assert.Contains("{0}", lang.IdleFmt);
        // nie rzuca FormatException
        _ = lang.In(TimeSpan.FromMinutes(5));
    }

    [Theory]
    [InlineData(0, "0 min")]
    [InlineData(1, "1 min")]
    [InlineData(59, "59 min")]
    [InlineData(60, "1 h")]
    [InlineData(65, "1 h 5 min")]
    [InlineData(24 * 60 + 30, "1 d 0 h 30 min")]
    public void Duration_formats_in_english(int minutes, string expected)
    {
        Assert.Equal(expected, Languages.English.Duration(TimeSpan.FromMinutes(minutes)));
    }

    [Fact]
    public void Duration_rounds_partial_minutes_up()
    {
        Assert.Equal("1 min", Languages.English.Duration(TimeSpan.FromSeconds(1)));
        Assert.Equal("2 min", Languages.English.Duration(TimeSpan.FromSeconds(61)));
    }

    [Fact]
    public void DayName_today_and_tomorrow()
    {
        var en = Languages.English;
        Assert.Equal(en.Today, en.DayName(DateTime.Today.AddHours(15)));
        Assert.Equal(en.Tomorrow, en.DayName(DateTime.Today.AddDays(1).AddHours(1)));
        Assert.NotEqual(en.Tomorrow, en.DayName(DateTime.Today.AddDays(2)));
    }
}
