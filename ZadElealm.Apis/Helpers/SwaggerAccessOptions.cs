namespace ZadElealm.Apis.Helpers
{
    public sealed class SwaggerAccessOptions
    {
        public const string SectionName = "SwaggerSettings";

        public string? Username { get; set; }
        public string? Password { get; set; }

        public bool IsConfigured => !string.IsNullOrEmpty(Username) && !string.IsNullOrEmpty(Password);
    }
}
