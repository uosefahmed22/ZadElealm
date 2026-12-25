using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Core.Errors;

namespace ZadElealm.Apis.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public abstract class ApiBaseController : ControllerBase
    {
        protected string CurrentUserId
            => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        protected string CurrentUserEmail
            => User.FindFirstValue(ClaimTypes.Email) ?? string.Empty;

        protected ObjectResult Respond(ApiResponse response)
            => StatusCode(response.StatusCode, response);

        protected ObjectResult UserNotFound()
            => Unauthorized(new ApiResponse(401, "المستخدم غير موجود"));
    }
}
