using System.Globalization;
using System.Text;

namespace Blog.Domain.Slugs;

public static class SlugGenerator
{
    public const int MaxLength = 80;

    /// <summary>
    /// Builds a URL-safe ASCII slug: Vietnamese diacritics are stripped, đ becomes d, and # and +
    /// are spelled out so "C#" and "C++" stay distinct. Returns an empty string when the text has
    /// no ASCII letter or digit left, which callers must reject.
    /// </summary>
    public static string Generate(string text)
    {
        var spelledOut = text.Replace("#", " sharp ").Replace("+", " plus ");
        var decomposed = spelledOut.Normalize(NormalizationForm.FormD);

        var slug = new StringBuilder(decomposed.Length);
        var separatorPending = false;

        foreach (var original in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(original) == UnicodeCategory.NonSpacingMark)
            {
                continue;
            }

            var ch = original is 'đ' or 'Đ' ? 'd' : char.ToLowerInvariant(original);
            if (!char.IsAsciiLetterOrDigit(ch))
            {
                separatorPending = true;
                continue;
            }

            if (separatorPending && slug.Length > 0)
            {
                slug.Append('-');
            }

            separatorPending = false;
            slug.Append(ch);
        }

        return slug.Length <= MaxLength ? slug.ToString() : slug.ToString(0, MaxLength).TrimEnd('-');
    }
}