using System.Text.Encodings.Web;
using System.Text.Json;
using AdminDashboard.Controllers;
using AdminDashboard.Dto;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Moq;
using Xunit;
using ZadElealm.Core.Enums;
using ZadElealm.Core.Errors;
using ZadElealm.Core.Models;
using ZadElealm.Core.Models.Identity;
using ZadElealm.Core.Service;

namespace ZadElealm.UnitTests.Dashboard;

public sealed class ReportControllerTests : DashboardTestBase
{
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    private readonly List<EmailMessage> _emails = [];
    private int _emailStatus = 200;

    [Fact]
    public async Task Index_ShowsEveryReportThatIsNotDeleted()
    {
        await SeedAsync();

        AssertModel(
            """
            [{"Id":1,"TitleOfTheIssue":"مشكلة <b>","Description":"وصف المشكلة","reportTypes":"Technical","AdminResponse":null,"IsSolved":false},{"Id":2,"TitleOfTheIssue":"مشكلة قديمة","Description":"وصف المشكلة","reportTypes":"Other","AdminResponse":"تم الحل","IsSolved":true}]
            """,
            await CreateController().Index());
    }

    [Fact]
    public async Task Details_ShowsOneReport()
    {
        await SeedAsync();

        AssertModel(
            """
            {"Id":2,"TitleOfTheIssue":"مشكلة قديمة","Description":"وصف المشكلة","reportTypes":"Other","AdminResponse":"تم الحل","IsSolved":true}
            """,
            await CreateController().Details(2));
    }

    [Theory]
    [InlineData(3)]
    [InlineData(99)]
    public async Task Details_WhenDeletedOrMissing_ReturnsNotFound(int id)
    {
        await SeedAsync();

        Assert.IsType<NotFoundResult>(await CreateController().Details(id));
    }

    [Fact]
    public async Task HandleReport_SavesTheTrimmedReplyAndEmailsAnEncodedCopy()
    {
        await SeedAsync();

        var response = GetResponse(await CreateController().HandleReport(
            new HandleReportDto { ReportId = 1, AdminResponse = "  رد <i>كامل</i>  " }));

        Assert.Equal(200, response.StatusCode);
        Assert.Equal("تم معالجة التقرير بنجاح", response.Message);
        var report = await DbContext.Reports.AsNoTracking().SingleAsync(item => item.Id == 1);
        Assert.True(report.IsSolved);
        Assert.Equal("رد <i>كامل</i>", report.AdminResponse);
        var email = Assert.Single(_emails);
        Assert.Equal("student@test.com", email.To);
        Assert.Equal("تم معالجة تقريرك", email.Subject);
        Assert.Contains(HtmlEncoder.Default.Encode("مشكلة <b>"), email.Body);
        Assert.Contains(HtmlEncoder.Default.Encode("رد <i>كامل</i>"), email.Body);
    }

    [Fact]
    public async Task HandleReport_WhenMissing_Returns404InTheBodyAndSendsNothing()
    {
        var response = GetResponse(await CreateController().HandleReport(
            new HandleReportDto { ReportId = 99, AdminResponse = "رد كامل على التقرير" }));

        Assert.Equal(404, response.StatusCode);
        Assert.Equal("التقرير غير موجود", response.Message);
        Assert.Empty(_emails);
    }

    [Fact]
    public async Task HandleReport_WhenTheStudentClosedTheAccount_StillSavesTheReply()
    {
        await SeedAsync();
        DbContext.Users.Single().IsDeleted = true;
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();

        var response = GetResponse(await CreateController().HandleReport(
            new HandleReportDto { ReportId = 1, AdminResponse = "رد كامل على التقرير" }));

        Assert.Equal(200, response.StatusCode);
        Assert.True((await DbContext.Reports.AsNoTracking().SingleAsync(item => item.Id == 1)).IsSolved);
        Assert.Empty(_emails);
    }

    [Fact]
    public async Task HandleReport_WhenTheEmailFails_SaysSo()
    {
        await SeedAsync();
        _emailStatus = 503;

        var response = GetResponse(await CreateController().HandleReport(
            new HandleReportDto { ReportId = 1, AdminResponse = "رد كامل على التقرير" }));

        Assert.Equal(200, response.StatusCode);
        Assert.NotEqual("تم معالجة التقرير بنجاح", response.Message);
    }

    [Fact]
    public async Task DeleteReport_RemovesTheReportOnce()
    {
        await SeedAsync();
        var controller = CreateController();

        Assert.Equal(200, GetResponse(await controller.DeleteReport(1)).StatusCode);
        Assert.Equal(404, GetResponse(await controller.DeleteReport(99)).StatusCode);
        Assert.False(await DbContext.Reports.AnyAsync(report => report.Id == 1));
    }

    private ReportController CreateController()
    {
        var email = new Mock<ISendEmailService>();
        email.Setup(service => service.SendEmailAsync(It.IsAny<EmailMessage>(), It.IsAny<CancellationToken>()))
            .Callback<EmailMessage, CancellationToken>((message, _) => _emails.Add(message))
            .ReturnsAsync(() => new ApiDataResponse(_emailStatus));
        return CreateController<ReportController>(CreateServices(services => services.AddSingleton(email.Object)));
    }

    private static void AssertModel(string expectedJson, IActionResult result)
        => Assert.Equal(expectedJson.Trim(), JsonSerializer.Serialize(Assert.IsType<ViewResult>(result).Model, Json));

    private static ApiDataResponse GetResponse(IActionResult result)
        => Assert.IsType<ApiDataResponse>(Assert.IsType<JsonResult>(result).Value);

    private async Task SeedAsync()
    {
        DbContext.Users.Add(new AppUser { Id = "u1", Email = "student@test.com", UserName = "student", DisplayName = "طالب" });
        DbContext.Reports.AddRange(
            CreateReport(1, "مشكلة <b>", ReportType.Technical),
            CreateReport(2, "مشكلة قديمة", ReportType.Other, reply: "تم الحل"),
            CreateReport(3, "محذوفة", ReportType.Other, isDeleted: true));
        await DbContext.SaveChangesAsync();
        DbContext.ChangeTracker.Clear();
    }

    private static Report CreateReport(int id, string title, ReportType type, string? reply = null, bool isDeleted = false)
        => new()
        {
            Id = id,
            TitleOfTheIssue = title,
            Description = "وصف المشكلة",
            reportTypes = type,
            AppUserId = "u1",
            AdminResponse = reply,
            IsSolved = reply != null,
            IsDeleted = isDeleted
        };
}
