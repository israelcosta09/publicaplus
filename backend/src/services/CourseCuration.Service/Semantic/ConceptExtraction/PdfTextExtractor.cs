using System.Text;
using System.Text.RegularExpressions;

namespace PublicaPlus.CourseCuration.Service.Semantic.ConceptExtraction;

public sealed partial class PdfTextExtractor
{
    [GeneratedRegex(@"\((?<text>(?:\\.|[^\\()]){2,200})\)\s*Tj", RegexOptions.Compiled)]
    internal static partial Regex PdfTjRegex();

    [GeneratedRegex(@"\[(?<array>[^\]]{2,400})\]\s*TJ", RegexOptions.Compiled)]
    internal static partial Regex PdfTjArrayRegex();

    [GeneratedRegex(@"\((?<text>(?:\\.|[^\\()]){1,200})\)", RegexOptions.Compiled)]
    internal static partial Regex PdfLiteralStringRegex();

    public string ExtractText(byte[] pdfBytes)
    {
        if (pdfBytes.Length == 0)
        {
            return string.Empty;
        }

        var rawLatin1 = Encoding.Latin1.GetString(pdfBytes);
        var segments = new List<string>();

        foreach (Match match in PdfTjRegex().Matches(rawLatin1))
        {
            var unescaped = UnescapePdfLiteral(match.Groups["text"].Value);
            if (!string.IsNullOrWhiteSpace(unescaped))
            {
                segments.Add(unescaped);
            }
        }

        foreach (Match match in PdfTjArrayRegex().Matches(rawLatin1))
        {
            var lineBuilder = new StringBuilder();
            foreach (Match part in PdfLiteralStringRegex().Matches(match.Groups["array"].Value))
            {
                lineBuilder.Append(UnescapePdfLiteral(part.Groups["text"].Value));
            }

            var line = lineBuilder.ToString().Trim();
            if (!string.IsNullOrWhiteSpace(line))
            {
                segments.Add(line);
            }
        }

        if (segments.Count > 0)
        {
            return string.Join(Environment.NewLine, segments);
        }

        var utf8Text = Encoding.UTF8.GetString(pdfBytes);
        if (!utf8Text.StartsWith("%PDF", StringComparison.Ordinal))
        {
            return utf8Text;
        }

        return string.Empty;
    }

    public string UnescapePdfLiteral(string raw)
        => raw
            .Replace(@"\(", "(")
            .Replace(@"\)", ")")
            .Replace(@"\\", @"\")
            .Replace(@"\n", "\n")
            .Replace(@"\r", "\r")
            .Replace(@"\t", " ")
            .Trim();
}
