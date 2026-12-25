using AdminDashboard.Dto;
using MediatR;
using ZadElealm.Core.Errors;

namespace AdminDashboard.Commands.AdminCommand
{
    public record AddAdminCommand : IRequest<ApiResponse>
    {
        public string DisplayName { get; init; }
        public string Email { get; init; }
        public string Password { get; init; }

        /// <summary>Email of the signed-in admin making the request.</summary>
        public string? RequestedByEmail { get; init; }
    }
}
