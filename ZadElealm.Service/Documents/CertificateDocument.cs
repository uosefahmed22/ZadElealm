using System.Reflection;
using QuestPDF.Drawing;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;
using ZadElealm.Core.Localization;

namespace ZadElealm.Service.Documents;

public sealed record CertificateDocumentModel(
    string StudentName,
    string QuizName,
    int Score,
    DateTime IssuedAtUtc,
    string CertificateReference);

/// <summary>
/// The portrait certificate. The frame, medal and seal come from CertificateArtwork.svg, drawn on a
/// 1000 x 1414 sheet; the text is placed over it using the same coordinates.
/// </summary>
public sealed class CertificateDocument : IDocument
{
    public const int HonourScore = 90;
    public const string HonourTitle = "شهادة تقدير";
    public const string PassTitle = "شهادة اجتياز";

    private const float SheetWidth = 1000;
    private const string BodyFont = "Zad Certificate Body";
    private const string BodyBoldFont = "Zad Certificate Body Bold";
    private const string FormalFont = "Zad Certificate Formal";
    private const float BodyAscent = 1.085f;
    private const float FormalAscent = 1.343f;

    private static readonly float Unit = PageSizes.A4.Width / SheetWidth;
    private static readonly Color Ink = Color.FromHex("#10302A");
    private static readonly Color Muted = Color.FromHex("#40534A");
    private static readonly string Artwork = LoadArtwork();

    private readonly CertificateDocumentModel _model;

    static CertificateDocument()
    {
        RegisterFont(BodyFont, "IBMPlexSansArabic-Regular.ttf");
        RegisterFont(BodyBoldFont, "IBMPlexSansArabic-SemiBold.ttf");
        RegisterFont(FormalFont, "ScheherazadeNew-Regular.ttf");
    }

    public CertificateDocument(CertificateDocumentModel model)
    {
        ArgumentNullException.ThrowIfNull(model);
        _model = model;
    }

    private bool IsHonour => _model.Score >= HonourScore;

    private string Title => TitleFor(_model.Score);

    public static string TitleFor(int score) => score >= HonourScore ? HonourTitle : PassTitle;

    public DocumentMetadata GetMetadata() => new()
    {
        Title = $"{Title} - {_model.QuizName}",
        Author = "منصة زاد العلم",
        Subject = $"{Title} للطالب {_model.StudentName}",
        Creator = "Zad Elealm",
        CreationDate = _model.IssuedAtUtc
    };

    public void Compose(IDocumentContainer container)
    {
        container.Page(page =>
        {
            page.Size(PageSizes.A4);
            page.Margin(0);
            page.PageColor(Color.FromHex("#FFFCF5"));
            page.ContentFromRightToLeft();
            page.DefaultTextStyle(style => style.FontFamily(BodyFont).FontColor(Ink));
            page.Content().Layers(ComposeLayers);
        });
    }

    private void ComposeLayers(LayersDescriptor layers)
    {
        // Yellow medal for an honours certificate, pale green for a pass.
        layers.PrimaryLayer().Svg(Artwork.Replace("{{medal}}", IsHonour ? "#FFF1BC" : "#DFE9DE"));

        Line(layers, "منصة زاد العلم", 352, 32);
        Line(layers, Title, 478, 128, FormalFont);
        Line(layers, "تُمنح هذه الشهادة إلى", 604, 31);
        ComposeName(layers);
        ComposeReason(layers);
        ComposeFact(layers, 764, $"{ArabicNumerals.Format(_model.Score)} من {ArabicNumerals.Format(100)}", "الدرجة");
        ComposeFact(layers, 236, ArabicNumerals.FormatDate(_model.IssuedAtUtc), "تاريخ الإصدار");
        Line(layers, _model.CertificateReference, 1343, 20, BodyBoldFont);
    }

    private void ComposeName(LayersDescriptor layers)
    {
        const float top = 640, height = 226, maxWidth = 720;

        var lines = CertificateNameLayout.Split(_model.StudentName);
        var longest = Math.Max(1, lines.Max(line => line.Length));
        var isLatin = _model.StudentName.Any(char.IsAsciiLetter);
        var size = Math.Min(lines.Count > 1 ? 86 : 138, maxWidth / (longest * (isLatin ? 0.52f : 0.42f)));

        layers.Layer()
            .PaddingTop(top * Unit)
            .PaddingHorizontal((SheetWidth - maxWidth) / 2 * Unit)
            .Height(height * Unit)
            .AlignMiddle()
            .ScaleToFit()
            .Text(text =>
            {
                text.AlignCenter();
                text.DefaultTextStyle(style => style
                    .FontFamily(FormalFont)
                    .FontSize(size * Unit)
                    .LineHeight(lines.Count > 1 ? 1.3f : 1.2f));
                text.Span(string.Join('\n', lines));
            });
    }

    private void ComposeReason(LayersDescriptor layers)
    {
        var reason = IsHonour
            ? "تقديرًا لإتمام متطلبات التعلم"
            : "لإتمام متطلبات التعلم";
        var result = IsHonour ? "بتقدير\u00A0ممتاز" : "بنجاح";

        layers.Layer()
            .PaddingTop(918 * Unit)
            .PaddingHorizontal(170 * Unit)
            .Height(196 * Unit)
            .AlignMiddle()
            .ScaleToFit()
            .Text(text =>
            {
                text.AlignCenter();
                text.DefaultTextStyle(style => style.FontSize(30 * Unit).FontColor(Muted).LineHeight(1.6f));
                text.Line(reason);
                // Non-breaking space: the closing word never drops to a line of its own.
                text.Line($"واجتياز «{_model.QuizName}»\u00A0{result}.");
                text.Span("نسأل الله أن يجعله علمًا نافعًا وعملًا متقبلًا.");
            });
    }

    private static void ComposeFact(LayersDescriptor layers, float center, string value, string label)
    {
        Line(layers, value, 1216, 36, BodyBoldFont, center: center, width: 290);
        Line(layers, label, 1283, 27, center: center, width: 290, color: Muted);
    }

    /// <summary>Draws one centred line whose baseline sits at the given height on the sheet.</summary>
    private static void Line(
        LayersDescriptor layers,
        string value,
        float baseline,
        float size,
        string font = BodyFont,
        float center = SheetWidth / 2,
        float width = 800,
        Color? color = null)
    {
        var ascent = font == FormalFont ? FormalAscent : BodyAscent;

        layers.Layer()
            .PaddingTop((baseline - size * ascent) * Unit)
            .PaddingLeft((center - width / 2) * Unit)
            .PaddingRight((SheetWidth - center - width / 2) * Unit)
            .AlignCenter()
            .Text(value)
            .FontFamily(font)
            .FontSize(size * Unit)
            .FontColor(color ?? Ink);
    }

    private static void RegisterFont(string name, string resource)
    {
        using var stream = OpenResource(resource);
        FontManager.RegisterFontWithCustomName(name, stream);
    }

    private static string LoadArtwork()
    {
        using var reader = new StreamReader(OpenResource("CertificateArtwork.svg"));
        return reader.ReadToEnd();
    }

    private static Stream OpenResource(string name)
        => Assembly.GetExecutingAssembly().GetManifestResourceStream(name)
           ?? throw new InvalidOperationException($"Missing embedded certificate resource: {name}");
}
