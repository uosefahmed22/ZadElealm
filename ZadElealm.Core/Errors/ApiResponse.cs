namespace ZadElealm.Core.Errors
{
    public class ApiResponse
    {
        public int StatusCode { get; set; }
        public string? Message { get; set; }
        public ApiResponse(int statusCode)
        {
            StatusCode = statusCode;
            Message = GetDefaultMessageForStatusCode(statusCode);
        }

        public ApiResponse(int statusCode, string? message = null)
        {
            StatusCode = statusCode;
            Message = message ?? GetDefaultMessageForStatusCode(statusCode);
        }
        protected string? GetDefaultMessageForStatusCode(int statusCode)
        {
            return statusCode switch
            {
                200 => "تمت العملية بنجاح",
                400 => "الطلب غير صالح",
                401 => "يجب تسجيل الدخول أولًا",
                403 => "ليس لديك صلاحية لتنفيذ هذا الإجراء",
                404 => "العنصر المطلوب غير موجود",
                500 => "حدث خطأ غير متوقع. حاول مرة أخرى",
                _ => null
            };
        }
    }
}
