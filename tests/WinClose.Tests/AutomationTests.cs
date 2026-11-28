using System.Text.Json;

namespace WinClose.Tests;

public class AutomationTests
{
    [Theory]
    [InlineData(DayOfWeek.Monday, 0b0000001)]
    [InlineData(DayOfWeek.Friday, 0b0010000)]
    [InlineData(DayOfWeek.Saturday, 0b0100000)]
    [InlineData(DayOfWeek.Sunday, 0b1000000)]
    public void DayBit_starts_week_on_monday(DayOfWeek day, int bit)
    {
        Assert.Equal(bit, RecurringAction.DayBit(day));
    }

    [Fact]
    public void Default_recurring_action_runs_on_weekdays_only()
    {
        var r = new RecurringAction();
        foreach (var d in Enum.GetValues<DayOfWeek>())
            Assert.Equal(d is not (DayOfWeek.Saturday or DayOfWeek.Sunday), r.RunsOn(d));
    }

    [Fact]
    public void AnyEnabled_reflects_active_rules()
    {
        Assert.False(new AutomationSettings().AnyEnabled);
        Assert.True(new AutomationSettings { IdleLogoff = true }.AnyEnabled);
        Assert.True(new AutomationSettings { Recurring = [new RecurringAction()] }.AnyEnabled);
        Assert.False(new AutomationSettings { Recurring = [new RecurringAction { Enabled = false }] }.AnyEnabled);
        Assert.False(new AutomationSettings { Recurring = [new RecurringAction { Days = 0 }] }.AnyEnabled);
    }

    [Fact]
    public void Settings_survive_json_round_trip()
    {
        var original = new AutomationSettings
        {
            IdleLogoff = true,
            IdleMinutes = 45,
            IdleWarningSeconds = 30,
            Recurring =
            [
                new RecurringAction { Action = PowerAction.Restart, Hour = 6, Minute = 15, Days = 0b1000001, WarningMinutes = 10 },
                new RecurringAction { Enabled = false, Action = PowerAction.Sleep },
            ],
        };

        var copy = JsonSerializer.Deserialize<AutomationSettings>(JsonSerializer.Serialize(original))!;

        Assert.Equal(original.IdleLogoff, copy.IdleLogoff);
        Assert.Equal(original.IdleMinutes, copy.IdleMinutes);
        Assert.Equal(original.IdleWarningSeconds, copy.IdleWarningSeconds);
        Assert.Equal(2, copy.Recurring.Count);
        var r = copy.Recurring[0];
        Assert.Equal((PowerAction.Restart, 6, 15, 0b1000001, 10), (r.Action, r.Hour, r.Minute, r.Days, r.WarningMinutes));
        Assert.False(copy.Recurring[1].Enabled);
        Assert.Equal(PowerAction.Sleep, copy.Recurring[1].Action);
    }

    [Fact]
    public void Summary_when_nothing_is_enabled()
    {
        var en = Languages.English;
        Assert.Equal(en.AutomationOff, en.AutomationSummary(new AutomationSettings()));
    }

    [Fact]
    public void Summary_lists_active_parts()
    {
        var en = Languages.English;
        var s = en.AutomationSummary(new AutomationSettings
        {
            IdleLogoff = true,
            IdleMinutes = 30,
            Recurring = [new RecurringAction(), new RecurringAction(), new RecurringAction { Enabled = false }],
        });

        Assert.StartsWith(en.Automation + ":", s);
        Assert.Contains(string.Format(en.RecurringFmt, 2), s);
        Assert.Contains(string.Format(en.IdleFmt, en.Minutes(30)), s);
    }

    [Fact]
    public void Only_shutdown_and_restart_are_scheduled_by_system()
    {
        Assert.True(PowerAction.Shutdown.ScheduledBySystem());
        Assert.True(PowerAction.Restart.ScheduledBySystem());
        Assert.False(PowerAction.Logoff.ScheduledBySystem());
        Assert.False(PowerAction.Sleep.ScheduledBySystem());
    }
}
