using QuestPDF.Fluent;
using QuestPDF.Infrastructure;
using System.Text;
using Xunit;
using ZadElealm.Service.Documents;

namespace ZadElealm.UnitTests.Documents;

public class CertificateDocumentTests
{
    [Fact]
    public void GeneratePdf_ProducesAValidPdfDocument()
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var model = new CertificateDocumentModel(
            "يوسف أحمد",
            "اختبار الفقه الإسلامي",
            92,
            new DateTime(2026, 8, 25, 12, 0, 0, DateTimeKind.Utc),
            "ZA-2026-PREVIEW01");

        var pdf = new CertificateDocument(model).GeneratePdf();

        Assert.True(pdf.Length > 5_000);
        Assert.Equal("%PDF", Encoding.ASCII.GetString(pdf, 0, 4));
    }

    [Theory]
    [InlineData("عبد الرحمن محمد عبد الله السيد إبراهيم الشافعي", "اختبار السيرة النبوية الشامل للمبتدئين والمتوسطين والمتقدمين", 74)]
    [InlineData("أحمد", "الفقه", 100)]
    [InlineData("Mohammed Abdelrahman Elsayed Ibrahim", "اختبار العقيدة", 90)]
    [InlineData("محمدعبدالرحمنعبداللهإبراهيمالسيدعبدالعزيزالشافعيالمصري", "اختبار التفسير", 60)]
    [InlineData("", "", 0)]
    public void Certificate_AlwaysFitsOnePage(string studentName, string quizName, int score)
    {
        QuestPDF.Settings.License = LicenseType.Community;
        var model = new CertificateDocumentModel(studentName, quizName, score, DateTime.UtcNow, "ZA-2026-7F3A91C4");

        var pages = new CertificateDocument(model)
            .GenerateImages(new ImageGenerationSettings { RasterDpi = 36 });

        Assert.Single(pages);
    }

    [Theory]
    [InlineData(89, "شهادة اجتياز")]
    [InlineData(90, "شهادة تقدير")]
    public void TitleFor_GivesHonoursFromNinety(int score, string expected)
        => Assert.Equal(expected, CertificateDocument.TitleFor(score));

    [Theory]
    [InlineData("يوسف أحمد", "يوسف أحمد")]
    [InlineData("عبد الرحمن محمد عبد الله السيد", "عبد الرحمن محمد|عبد الله السيد")]
    [InlineData("  فاطمة   الزهراء محمود السيد ", "فاطمة الزهراء|محمود السيد")]
    public void NameLayout_KeepsCompoundNamesTogether(string name, string expected)
        => Assert.Equal(expected.Split('|'), CertificateNameLayout.Split(name));
}
