namespace ZadElealm.Core.Errors
{
    public class ApiValidationErrorResponse : ApiResponse
    {
        public IEnumerable<string> Errors { get; set; }
        public ApiValidationErrorResponse() : base(400, "راجع البيانات المدخلة وحاول مرة أخرى")
        {
        }
    }
}
