using OrangeFilters.ConsoleApp.Clients;
using Xunit;

namespace OrangeFilters.Analytics.Tests;

public sealed class ClientNotesTests
{
    [Theory]
    [InlineData("  Позвонить  ", "Позвонить")]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void A_note_is_trimmed_and_an_empty_one_is_refused(string? text, string? kept) => Assert.Equal(kept, ClientNotes.Note(text));

    [Fact]
    public void A_note_longer_than_the_limit_is_refused()
    {
        Assert.NotNull(ClientNotes.Note(new string('a', ClientNotes.MaxNote)));
        Assert.Null(ClientNotes.Note(new string('a', ClientNotes.MaxNote + 1)));
    }

    [Theory]
    [InlineData("  нужна   помощь ", "нужна помощь")]
    [InlineData("VIP", "VIP")]
    [InlineData(" ", null)]
    public void A_tag_is_trimmed_with_single_spaces(string? tag, string? kept) => Assert.Equal(kept, ClientNotes.Tag(tag));

    [Fact]
    public void A_tag_longer_than_the_limit_is_refused() => Assert.Null(ClientNotes.Tag(new string('x', ClientNotes.MaxTag + 1)));
}
