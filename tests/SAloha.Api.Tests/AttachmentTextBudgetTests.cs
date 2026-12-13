using System.IO.Compression;
using System.Text;
using SAloha.Api.Core.Search;

namespace SAloha.Api.Tests;

/// <summary>
/// RAG-12: the reading ceiling of the XML of an attachment applies to the whole file, all parts together.
/// Tests without a database or the API: the extraction is called directly.
/// </summary>
public class AttachmentTextBudgetTests
{
    private const string Drawing = "http://schemas.openxmlformats.org/drawingml/2006/main";

    private static byte[] Pptx(IEnumerable<string> slides)
    {
        using var ms = new MemoryStream();
        using (var zip = new ZipArchive(ms, ZipArchiveMode.Create, leaveOpen: true))
        {
            var n = 0;
            foreach (var xml in slides)
            {
                using var w = new StreamWriter(zip.CreateEntry($"ppt/slides/slide{++n}.xml", CompressionLevel.Fastest).Open());
                w.Write(xml);
            }
        }
        return ms.ToArray();
    }

    /// <summary>A slide of about <paramref name="chars"/> characters of XML without text, then a word.</summary>
    private static string Slide(int chars, string word)
    {
        var sb = new StringBuilder($"<a:d xmlns:a=\"{Drawing}\">", chars + 200);
        const string filler = "<a:r a=\"1\"/>";
        for (var i = 0; i < chars / filler.Length; i++) sb.Append(filler);
        return sb.Append($"<a:p><a:r><a:t>{word}</a:t></a:r></a:p></a:d>").ToString();
    }

    [Fact]
    public async Task RAG_12_the_reading_ceiling_applies_to_the_whole_file()
    {
        // Six slides of 6 million characters: 36 million in total, each below the ceiling.
        var bytes = Pptx(Enumerable.Range(1, 6).Select(i => Slide(6_000_000, $"mot{i}")));
        var text = await AttachmentText.ExtractAsync("lourde.pptx", new MemoryStream(bytes));

        // The 20 million budget covers the first three in full; the fourth is cut before its word.
        Assert.Contains("mot1", text);
        Assert.Contains("mot3", text);
        Assert.DoesNotContain("mot4", text);
        Assert.DoesNotContain("mot6", text);
    }

    [Fact]
    public async Task RAG_12_an_ordinary_presentation_is_read_in_full()
    {
        var bytes = Pptx(Enumerable.Range(1, 12).Select(i => Slide(2_000, $"titre{i}")));
        var text = await AttachmentText.ExtractAsync("ordinaire.pptx", new MemoryStream(bytes));
        for (var i = 1; i <= 12; i++) Assert.Contains($"titre{i}\n\n", text);
        // slide2 before slide10: the order of the slides is kept.
        Assert.True(text!.IndexOf("titre2\n", StringComparison.Ordinal) < text.IndexOf("titre10", StringComparison.Ordinal));
    }
}
