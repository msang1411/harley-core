using System.Text;
using Blog.Domain.Slugs;

namespace Blog.Tests;

public sealed class SlugGeneratorTests
{
    [Theory]
    [InlineData("Công nghệ thông tin", "cong-nghe-thong-tin")]
    [InlineData("Đường đi lên Đà Lạt", "duong-di-len-da-lat")]
    [InlineData("Hương Giang", "huong-giang")]
    [InlineData("C#", "c-sharp")]
    [InlineData("C++", "c-plus-plus")]
    [InlineData("  Hello,   World!  ", "hello-world")]
    [InlineData(".NET 9", "net-9")]
    [InlineData("ASP.NET Core", "asp-net-core")]
    [InlineData("---abc---", "abc")]
    [InlineData("!!!", "")]
    [InlineData("日本語", "")]
    public void Generate_ProducesTheExpectedSlug(string text, string expected)
    {
        Assert.Equal(expected, SlugGenerator.Generate(text));
    }

    [Fact]
    public void Generate_TreatsComposedAndDecomposedInputTheSame()
    {
        const string text = "Việt Nam – Đất nước";

        var composed = SlugGenerator.Generate(text.Normalize(NormalizationForm.FormC));
        var decomposed = SlugGenerator.Generate(text.Normalize(NormalizationForm.FormD));

        Assert.Equal("viet-nam-dat-nuoc", composed);
        Assert.Equal(composed, decomposed);
    }

    [Fact]
    public void Generate_LimitsTheLength_WithoutEndingInADash()
    {
        var slug = SlugGenerator.Generate(string.Concat(Enumerable.Repeat("abcdefghi ", 20)));

        Assert.True(slug.Length <= SlugGenerator.MaxLength);
        Assert.False(slug.EndsWith('-'));
    }

    [Fact]
    public void Generate_IsIdempotent()
    {
        var once = SlugGenerator.Generate("Công nghệ C# & .NET");

        Assert.Equal(once, SlugGenerator.Generate(once));
    }
}