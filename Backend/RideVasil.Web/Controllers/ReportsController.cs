using System.Security.Claims;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RideVasil.Services.DTOs.Reports;
using RideVasil.Services.Interfaces;

namespace RideVasil.Web.Controllers
{
    // Users report other users here; the admin handles reports in AdminController
    [ApiController]
    [Route("api/reports")]
    [Authorize]
    public class ReportsController : ControllerBase
    {
        private readonly IReportService _reportService;

        public ReportsController(IReportService reportService)
        {
            _reportService = reportService;
        }

        // POST api/reports
        [HttpPost]
        public async Task<IActionResult> Create([FromBody] CreateReportRequest request)
        {
            var userId = Guid.Parse(User.FindFirst(ClaimTypes.NameIdentifier)!.Value);

            await _reportService.CreateAsync(userId, request);

            return NoContent();
        }
    }
}
