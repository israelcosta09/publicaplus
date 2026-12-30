using System.Text;
using PublicaPlus.DegreePlanning.Service.Semantic.PdfExtraction.Models;
using UglyToad.PdfPig;

namespace PublicaPlus.DegreePlanning.Service.Semantic.PdfExtraction;

public sealed class PdfTextExtractor
{
    public async Task<ExtractedDocumentText> ExtractAsync(Stream stream, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(stream);

        using var memoryStream = new MemoryStream();
        await stream.CopyToAsync(memoryStream, cancellationToken);
        var bytes = memoryStream.ToArray();

        if (bytes.Length >= 4
            && bytes[0] == (byte)'%'
            && bytes[1] == (byte)'P'
            && bytes[2] == (byte)'D'
            && bytes[3] == (byte)'F')
        {
            using var document = PdfDocument.Open(bytes);
            var builder = new StringBuilder();
            var pageCount = 0;

            foreach (var page in document.GetPages())
            {
                if (pageCount > 0)
                {
                    builder.AppendLine();
                }

                builder.Append(page.Text);
                pageCount++;
            }

            return new ExtractedDocumentText(builder.ToString(), pageCount, true);
        }

        var utf8Text = Encoding.UTF8.GetString(bytes).TrimStart('\uFEFF');
        return new ExtractedDocumentText(utf8Text, 1, false);
    }
}
