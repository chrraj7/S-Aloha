using System.IO.Compression;
using System.Text;
using Tafarina.Api.Core.Search;

namespace Tafarina.Api.Tests;

/// <summary>
/// RAG-12 : le plafond de lecture du XML d'une pièce jointe vaut pour le fichier entier, toutes parties confondues.
/// Tests sans base ni API : l'extraction est appelée directement.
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

    /// <summary>Une diapositive d'environ <paramref name="chars"/> caractères de XML sans texte, puis un mot.</summary>
    private static string Slide(int chars, string word)
    {
        var sb = new StringBuilder($"<a:d xmlns:a=\"{Drawing}\">", chars + 200);
        const string filler = "<a:r a=\"1\"/>";
        for (var i = 0; i < chars / filler.Length; i++) sb.Append(filler);
        return sb.Append($"<a:p><a:r><a:t>{word}</a:t></a:r></a:p></a:d>").ToString();
    }

    [Fact]
    public async Task RAG_12_le_plafond_de_lecture_vaut_pour_le_fichier_entier()
    {
        // Six diapositives de 6 millions de caractères : 36 millions au total, chacune sous le plafond.
        var bytes = Pptx(Enumerable.Range(1, 6).Select(i => Slide(6_000_000, $"mot{i}")));
        var text = await AttachmentText.ExtractAsync("lourde.pptx", new MemoryStream(bytes));

        // Le budget de 20 millions couvre les trois premières en entier ; la quatrième est coupée avant son mot.
        Assert.Contains("mot1", text);
        Assert.Contains("mot3", text);
        Assert.DoesNotContain("mot4", text);
        Assert.DoesNotContain("mot6", text);
    }

    [Fact]
    public async Task RAG_12_une_presentation_ordinaire_est_lue_en_entier()
    {
        var bytes = Pptx(Enumerable.Range(1, 12).Select(i => Slide(2_000, $"titre{i}")));
        var text = await AttachmentText.ExtractAsync("ordinaire.pptx", new MemoryStream(bytes));
        for (var i = 1; i <= 12; i++) Assert.Contains($"titre{i}\n\n", text);
        // slide2 avant slide10 : l'ordre des diapositives est gardé.
        Assert.True(text!.IndexOf("titre2\n", StringComparison.Ordinal) < text.IndexOf("titre10", StringComparison.Ordinal));
    }
}
