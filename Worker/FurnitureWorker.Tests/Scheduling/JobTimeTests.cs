using FurnitureWorker.Application.Scheduling;

namespace FurnitureWorker.Tests.Scheduling;

public sealed class JobTimeTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    public void An_empty_setting_means_never(string? text)
    {
        Assert.True(JobTime.Parse(text).IsNever);
        Assert.True(JobTime.TryParse(text, out var time));
        Assert.True(time.IsNever);
    }

    [Theory]
    [InlineData("02:30", 2, 30)]
    [InlineData("2:05", 2, 5)]
    [InlineData(" 23:59 ", 23, 59)]
    public void A_time_of_day_is_read_as_a_TimeSpan(string text, int hours, int minutes)
    {
        var time = JobTime.Parse(text);

        Assert.Equal(new TimeSpan(hours, minutes, 0), time.Value);
    }

    [Fact]
    public void A_day_part_is_accepted_like_the_legacy_TimeSpan_parse()
    {
        Assert.Equal(new TimeSpan(1, 2, 0, 0), JobTime.Parse("1.02:00").Value);
    }

    [Theory]
    [InlineData("abc")]
    [InlineData("25:99")]
    public void Anything_else_is_an_error(string text)
    {
        Assert.Throws<FormatException>(() => JobTime.Parse(text));
        Assert.False(JobTime.TryParse(text, out _));
    }

    [Fact]
    public void Shows_as_hours_and_minutes()
    {
        Assert.Equal("02:30", JobTime.Parse("02:30").ToString());
        Assert.Equal("never", JobTime.Never.ToString());
    }
}
