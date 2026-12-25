using Microsoft.AspNetCore.Identity;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;

namespace ZadElealm.Apis.Accounts;

/// <summary>
/// Issues a confirmation token for an account and emails its link.
/// The caller picks the wording and decides what a failed delivery means.
/// </summary>
public sealed class ConfirmationEmailSender
{
    private readonly UserManager<AppUser> _userManager;
    private readonly ISendEmailService _sendEmailService;
    private readonly ConfirmationLinkFactory _confirmationLinks;

    public ConfirmationEmailSender(
        UserManager<AppUser> userManager,
        ISendEmailService sendEmailService,
        ConfirmationLinkFactory confirmationLinks)
    {
        _userManager = userManager;
        _sendEmailService = sendEmailService;
        _confirmationLinks = confirmationLinks;
    }

    /// <param name="user">The account to confirm.</param>
    /// <param name="buildBody">Builds the email body from the display name and the confirmation link.</param>
    /// <param name="cancellationToken">Cancels the delivery.</param>
    /// <returns>Whether the email was accepted for delivery.</returns>
    public async Task<bool> SendAsync(
        AppUser user,
        Func<string, string, string> buildBody,
        CancellationToken cancellationToken)
    {
        var token = await _userManager.GenerateEmailConfirmationTokenAsync(user);
        var confirmationLink = _confirmationLinks.Create(token, user.Id);

        var result = await _sendEmailService.SendEmailAsync(new EmailMessage
        {
            To = user.Email!,
            Subject = "تأكيد البريد الإلكتروني",
            Body = buildBody(user.DisplayName, confirmationLink)
        }, cancellationToken);

        return result.StatusCode == 200;
    }
}
