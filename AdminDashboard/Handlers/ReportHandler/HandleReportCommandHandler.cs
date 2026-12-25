using ZadElealm.Core.Errors;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Models;
using ZadElealm.Core.Repositories;
using ZadElealm.Core.Service;
using ZadElealm.Core.Specifications;
using MediatR;
using AdminDashboard.Commands.ReportCommand;
using System.Text.Encodings.Web;

namespace AdminDashboard.Handlers.ReportHandler
{
    public class HandleReportCommandHandler : IRequestHandler<HandleReportCommand, ApiDataResponse>
    {
        private readonly IUnitOfWork _unitOfWork;
        private readonly ISendEmailService _emailService;

        public HandleReportCommandHandler(IUnitOfWork unitOfWork, ISendEmailService emailService)
        {
            _unitOfWork = unitOfWork;
            _emailService = emailService;
        }

        public async Task<ApiDataResponse> Handle(HandleReportCommand request, CancellationToken cancellationToken)
        {
            var report = await _unitOfWork.Repository<Report>().GetEntityAsync(request.ReportId, cancellationToken);

            if (report == null)
                return new ApiDataResponse(404, null, "التقرير غير موجود");

            report.AdminResponse = request.AdminResponse;
            report.IsSolved = true;
            _unitOfWork.Repository<Report>().Update(report);
            await _unitOfWork.Complete(cancellationToken);

            // A closed account is hidden together with everything joined to it, so its report is found without it.
            var reportWithStudent = await _unitOfWork.Repository<Report>()
                .GetEntityWithSpecAsync(new ReportWithAppUserSpecification(request.ReportId), cancellationToken);
            if (reportWithStudent?.AppUser?.Email is not { } studentEmail)
                return new ApiDataResponse(200, null, "تم حفظ الرد، ولم يُرسل بريد لأن صاحب التقرير أغلق حسابه.");

            var safeTitle = HtmlEncoder.Default.Encode(report.TitleOfTheIssue);
            var safeResponse = HtmlEncoder.Default.Encode(request.AdminResponse);
            var emailMessage = new EmailMessage
            {
                To = studentEmail,
                Subject = "تم معالجة تقريرك",
                Body = $@"
                <h2>تم معالجة تقريرك</h2>
                <p>عنوان التقرير: {safeTitle}</p>
                <p>رد الإدارة: {safeResponse}</p>"
            };

            var email = await _emailService.SendEmailAsync(emailMessage, cancellationToken);

            return new ApiDataResponse(200, null, email.StatusCode == 200
                ? "تم معالجة التقرير بنجاح"
                : "تم حفظ الرد، لكن تعذر إرسال البريد إلى صاحب التقرير.");
        }
    }
}
