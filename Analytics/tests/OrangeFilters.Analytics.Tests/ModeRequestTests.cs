using OrangeFilters.Analytics.Reports;
using OrangeFilters.ConsoleApp.Clients;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

/// <summary>Task 5.3.1: what the console accepts for a mode request and how the card shows the latest one.</summary>
public sealed class ModeRequestTests
{
    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("  ", null)]
    [InlineData("0.5", 0.5)]
    [InlineData(" 0,25 ", 0.25)]
    [InlineData("1", 1.0)]
    public void A_sample_is_a_share_above_0_and_up_to_1_or_nothing(string? text, double? expected)
    {
        Assert.True(ModeRequests.TryParseSample(text, out var sample));
        Assert.Equal(expected, sample);
    }

    [Theory]
    [InlineData("0")]
    [InlineData("-0.1")]
    [InlineData("1.01")]
    [InlineData("50%")]
    [InlineData("половина")]
    [InlineData("NaN")]
    public void Anything_else_is_refused(string text) => Assert.False(ModeRequests.TryParseSample(text, out _));

    [Theory]
    [InlineData(null, "ждёт применения")]
    [InlineData("applied", "применено")]
    [InlineData("not_installed", "не применено: приложение удалено")]
    [InlineData("not_ready", "не применено: магазин ещё не настроен")]
    [InlineData("failed", "ошибка: приложение не смогло применить")]
    public void The_card_says_where_the_request_stands(string? result, string state) =>
        Assert.Equal(state, new ModeRequestStatus("full", null, "gus", DateTimeOffset.UnixEpoch, result).State);

    [Fact]
    public void The_card_names_the_mode_and_the_sample() =>
        Assert.Equal("full, доля 0.5 — ждёт применения", new ModeRequestStatus("full", 0.5, "gus", DateTimeOffset.UnixEpoch, null).Text);
}
