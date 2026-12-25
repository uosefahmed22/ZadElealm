using System.Net;

namespace ZadElealm.Apis.Helpers;

public static class AccountEmailTemplates
{
    public static string ChangeEmailOtp(string otp) => BuildLayout(
        "تأكيد تغيير البريد الإلكتروني",
        "استخدم رمز التحقق التالي لإكمال تغيير بريد تسجيل الدخول:",
        BuildOtpBlock(otp) +
        Paragraph("الرمز صالح لفترة محدودة، فلا تشاركه مع أي شخص.") +
        SecurityNotice("إذا لم تطلب تغيير بريدك الإلكتروني، تجاهل هذه الرسالة ولن يتغير بريدك."));

    public static string PasswordResetOtp(string displayName, string otp) => BuildLayout(
        "إعادة تعيين كلمة المرور",
        $"مرحبًا {Encode(displayName)}، تلقينا طلبًا لإعادة تعيين كلمة المرور الخاصة بحسابك.",
        BuildOtpBlock(otp) +
        Paragraph("أدخل هذا الرمز في المنصة لإكمال إعادة تعيين كلمة المرور.") +
        SecurityNotice("إذا لم تطلب إعادة تعيين كلمة المرور، تجاهل هذه الرسالة ولا تشارك الرمز."));

    public static string WelcomeConfirmation(string displayName, string confirmationUrl) =>
        BuildActionEmail(
            "مرحبًا بك في زاد تعلم",
            $"مرحبًا {Encode(displayName)}، شكرًا لانضمامك إلينا. أكّد بريدك الإلكتروني لتفعيل حسابك.",
            "تأكيد البريد الإلكتروني",
            confirmationUrl,
            "إذا لم تنشئ هذا الحساب، يمكنك تجاهل الرسالة.");

    public static string ConfirmationReminder(string displayName, string confirmationUrl) =>
        BuildActionEmail(
            "تأكيد البريد الإلكتروني",
            $"مرحبًا {Encode(displayName)}، اضغط على الزر التالي لتأكيد بريدك الإلكتروني وإكمال تفعيل حسابك.",
            "تأكيد البريد الإلكتروني",
            confirmationUrl,
            "إذا لم تطلب هذه الرسالة، يمكنك تجاهلها بأمان.");

    public static string EmailChangedNewAddress() => BuildLayout(
        "تم تحديث البريد الإلكتروني",
        "تم تحديث بريد تسجيل الدخول بنجاح.",
        Paragraph("يمكنك الآن تسجيل الدخول إلى زاد تعلم باستخدام هذا البريد الإلكتروني."));

    private static string BuildActionEmail(
        string title,
        string introduction,
        string actionText,
        string actionUrl,
        string securityMessage) => BuildLayout(
            title,
            introduction,
            $"""
            <div style="margin:28px 0;text-align:center">
              <a href="{Encode(actionUrl)}" style="display:inline-block;padding:14px 28px;border-radius:8px;background:#1c483d;color:#ffffff;font-size:16px;font-weight:700;text-decoration:none">{Encode(actionText)}</a>
            </div>
            {SecurityNotice(securityMessage)}
            """);

    private static string BuildOtpBlock(string otp) => $"""
        <div dir="ltr" style="margin:26px auto;padding:18px 24px;border:2px solid #f4d55c;border-radius:10px;background:#fffdf9;color:#1c483d;font-family:Arial,sans-serif;font-size:32px;font-weight:700;letter-spacing:8px;text-align:center">{Encode(ZadElealm.Core.Localization.ArabicNumerals.Localize(otp))}</div>
        """;

    private static string Paragraph(string text) =>
        $"<p style=\"margin:18px 0 0;color:#4b5d52;font-size:15px;line-height:1.9\">{Encode(text)}</p>";

    private static string SecurityNotice(string text) => $"""
        <div style="margin-top:24px;padding:14px 16px;border-right:4px solid #f4d55c;background:#fcf3cf;color:#5c4a12;font-size:14px;line-height:1.8">{Encode(text)}</div>
        """;

    private static string BuildLayout(string title, string introduction, string content) => $"""
        <!doctype html>
        <html lang="ar" dir="rtl">
          <head>
            <meta charset="utf-8">
            <meta name="viewport" content="width=device-width,initial-scale=1">
            <title>{Encode(title)}</title>
          </head>
          <body dir="rtl" style="margin:0;padding:0;background:#f5f1e9;color:#10302a;font-family:Tahoma,Arial,sans-serif">
            <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="background:#f5f1e9">
              <tr>
                <td align="center" style="padding:28px 14px">
                  <table role="presentation" width="100%" cellspacing="0" cellpadding="0" style="max-width:600px;border:1px solid #d0cdc1;border-radius:12px;background:#fffdf9;overflow:hidden;text-align:right">
                    <tr>
                      <td style="padding:20px 28px;background:#1c483d;color:#ffffff;font-size:20px;font-weight:700">زاد تعلم</td>
                    </tr>
                    <tr>
                      <td style="padding:32px 28px">
                        <h1 style="margin:0 0 16px;color:#1c483d;font-size:25px;line-height:1.5">{Encode(title)}</h1>
                        <p style="margin:0;color:#4b5d52;font-size:16px;line-height:1.9">{introduction}</p>
                        {content}
                      </td>
                    </tr>
                    <tr>
                      <td style="padding:16px 28px;border-top:1px solid #e5e2da;color:#5a6a5e;font-size:12px;text-align:center">رسالة آلية من منصة زاد تعلم، يرجى عدم الرد عليها.</td>
                    </tr>
                  </table>
                </td>
              </tr>
            </table>
          </body>
        </html>
        """;

    private static string Encode(string? value) => WebUtility.HtmlEncode(value ?? string.Empty);
}
