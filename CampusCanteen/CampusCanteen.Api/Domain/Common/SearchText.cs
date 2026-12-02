using System.Globalization;
using System.Text;

namespace CampusCanteen.Api.Domain.Common;

public static class SearchText
{
    public static string Normalize(string? value)
    {
        if (string.IsNullOrEmpty(value))
            return string.Empty;

        var decomposed = value.Normalize(NormalizationForm.FormD);
        var normalized = new StringBuilder(decomposed.Length);
        foreach (var character in decomposed)
        {
            var category = CharUnicodeInfo.GetUnicodeCategory(character);
            if (category is not UnicodeCategory.NonSpacingMark
                and not UnicodeCategory.SpacingCombiningMark
                and not UnicodeCategory.EnclosingMark)
                normalized.Append(char.ToLowerInvariant(character));
        }

        return normalized.ToString().Trim();
    }
}
