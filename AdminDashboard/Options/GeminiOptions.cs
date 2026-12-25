namespace AdminDashboard.Options;

public sealed class GeminiOptions
{
    public const string SectionName = "Gemini";

    private static readonly string[] DefaultModels = ["gemini-helium", "gemini-3.8-flash", "gemini-3.6-flash"];

    public string ApiKey { get; set; } = string.Empty;

    /// <summary>Tried in order: the next one answers when the one before it is busy or out of quota.</summary>
    public string[] Models { get; set; } = [];

    /// <summary>Answers in a second or two. Good enough to name a topic, but its questions are weak.</summary>
    public string QuickModel { get; set; } = "gemini-3.5-flash-lite";

    public IReadOnlyList<string> ModelsToTry => Models.Length > 0 ? Models : DefaultModels;
}
