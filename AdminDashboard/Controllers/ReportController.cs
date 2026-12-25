using AdminDashboard.Commands.ReportCommand;
using AdminDashboard.Queries.ReportQuery;
using AdminDashboard.Dto;
using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ZadElealm.Apis.Dtos;

namespace AdminDashboard.Controllers
{
    [Authorize(Roles = "Admin")]
    public class ReportController : Controller
    {
        private readonly IMediator _mediator;

        public ReportController(IMediator mediator)
        {
            _mediator = mediator;
        }
        public async Task<IActionResult> Index()  
        {
            var command = new GetAllReportsQuery();
            var response = await _mediator.Send(command);  

            if (response.StatusCode == 200)  
            {
                var reports = (IEnumerable<ReportDto>)response.Data;  
                return View(reports);
            }

            return View(new List<ReportDto>());
        }
        public async Task<IActionResult> Details(int id)
        {
            var command = new GetReportDetailsQuery { Id = id };
            var response = await _mediator.Send(command);

            if (response.StatusCode == 200)
            {
                var report = (ReportDto)response.Data;
                return View(report);
            }

            return NotFound();
        }

        [HttpPost]
        public async Task<IActionResult> HandleReport(HandleReportDto dto)
        {
            if (!ModelState.IsValid)
            {
                var message = ModelState.Values
                    .SelectMany(entry => entry.Errors)
                    .Select(error => error.ErrorMessage)
                    .FirstOrDefault() ?? "البيانات غير صحيحة";
                return BadRequest(new { statusCode = 400, message });
            }

            var command = new HandleReportCommand
            {
                ReportId = dto.ReportId,
                AdminResponse = dto.AdminResponse.Trim()
            };

            var response = await _mediator.Send(command);
            return Json(response);
        }

        [HttpPost]
        public async Task<IActionResult> DeleteReport(int id)
        {
            var command = new DeleteReportCommand { ReportId = id };
            var response = await _mediator.Send(command);
            return Json(response);
        }
    }
}
