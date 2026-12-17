using FilterApp.Application.Stores;

namespace FilterApp.Tests.Application;

public sealed class StoreHashTests
{
    [Theory]
    [InlineData("abc123", "abc123")]
    [InlineData("stores/abc123", "abc123")]
    [InlineData("STORES/Abc123", "Abc123")]
    [InlineData("  stores/x9  ", "x9")]
    public void Accepts_the_hash_with_or_without_the_stores_prefix(string text, string expected)
    {
        Assert.True(StoreHash.TryParse(text, out var hash));
        Assert.Equal(expected, hash.Value);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("stores/")]
    [InlineData("../etc")]
    [InlineData("abc\\def")]
    [InlineData("abc def")]
    [InlineData("abc'; DROP TABLE x;--")]
    [InlineData("a123456789012345678901234567890123")]
    public void Rejects_anything_that_is_not_letters_and_digits(string? text)
    {
        Assert.False(StoreHash.TryParse(text, out _));
        Assert.Throws<FormatException>(() => StoreHash.Parse(text));
    }

    [Fact]
    public void Equal_hashes_are_equal() => Assert.Equal(StoreHash.Parse("stores/abc"), StoreHash.Parse("abc"));
}
