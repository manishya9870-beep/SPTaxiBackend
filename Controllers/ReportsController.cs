using System.Globalization;
using System.Text;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using TaxiBackend.Data;
using TaxiBackend.Models;

namespace TaxiBackend.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    [Authorize(Roles = "Admin")]
    public class ReportsController : ControllerBase
    {
        private readonly AppDbContext _db;

        public ReportsController(AppDbContext db) => _db = db;

        [HttpGet("earnings")]
        public async Task<IActionResult> Earnings(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] string groupBy = "daily")
        {
            var report = await BuildEarningsReportAsync(from, to, groupBy);
            return Ok(new
            {
                from = report.From,
                to = report.To,
                groupBy = report.GroupBy,
                companyTotal = report.CompanyTotal,
                tripCount = report.TripCount,
                byDriver = report.ByDriver.Select(d => new
                {
                    driverId = d.DriverId,
                    driverName = d.DriverName,
                    tripCount = d.TripCount,
                    totalFare = d.TotalFare
                }),
                series = report.Series.Select(s => new
                {
                    period = s.Period,
                    tripCount = s.TripCount,
                    totalFare = s.TotalFare
                })
            });
        }

        [HttpGet("earnings/export")]
        public async Task<IActionResult> ExportEarnings(
            [FromQuery] DateTime? from,
            [FromQuery] DateTime? to,
            [FromQuery] string groupBy = "daily",
            [FromQuery] string format = "csv")
        {
            var report = await BuildEarningsReportAsync(from, to, groupBy);

            if (string.Equals(format, "csv", StringComparison.OrdinalIgnoreCase))
            {
                var csv = BuildEarningsCsv(report);
                var fileName = $"earnings-{report.From:yyyyMMdd}-{report.To:yyyyMMdd}.csv";
                return File(Encoding.UTF8.GetBytes(csv), "text/csv", fileName);
            }

            return BadRequest(new { error = "Supported format: csv" });
        }

        private async Task<EarningsReportPayload> BuildEarningsReportAsync(
            DateTime? from,
            DateTime? to,
            string groupBy)
        {
            var fromUtc = from?.ToUniversalTime() ?? DateTime.UtcNow.AddDays(-30);
            var toUtc = to?.ToUniversalTime() ?? DateTime.UtcNow;

            var completed = await _db.Bookings
                .Where(b => b.Status == BookingStatus.Completed &&
                            b.CompletedAt >= fromUtc &&
                            b.CompletedAt <= toUtc &&
                            b.DriverId != null)
                .ToListAsync();

            var driverLookup = await _db.Drivers
                .AsNoTracking()
                .ToDictionaryAsync(d => d.Id, d => d.Name);

            var driverRows = completed
                .GroupBy(b => b.DriverId!.Value)
                .Select(g => new EarningsDriverRow(
                    g.Key,
                    driverLookup.TryGetValue(g.Key, out var name) ? name : "Unknown",
                    g.Count(),
                    g.Sum(x => x.Fare)))
                .OrderByDescending(x => x.TotalFare)
                .ToList();

            List<EarningsSeriesRow> series;
            if (string.Equals(groupBy, "monthly", StringComparison.OrdinalIgnoreCase))
            {
                series = completed
                    .Where(b => b.CompletedAt.HasValue)
                    .GroupBy(b => new { b.CompletedAt!.Value.Year, b.CompletedAt!.Value.Month })
                    .OrderBy(g => g.Key.Year).ThenBy(g => g.Key.Month)
                    .Select(g => new EarningsSeriesRow(
                        $"{g.Key.Year:D4}-{g.Key.Month:D2}",
                        g.Count(),
                        g.Sum(x => x.Fare)))
                    .ToList();
            }
            else
            {
                series = completed
                    .Where(b => b.CompletedAt.HasValue)
                    .GroupBy(b => b.CompletedAt!.Value.Date)
                    .OrderBy(g => g.Key)
                    .Select(g => new EarningsSeriesRow(
                        g.Key.ToString("yyyy-MM-dd"),
                        g.Count(),
                        g.Sum(x => x.Fare)))
                    .ToList();
            }

            return new EarningsReportPayload(
                fromUtc,
                toUtc,
                groupBy,
                completed.Sum(b => b.Fare),
                completed.Count,
                driverRows,
                series);
        }

        private static string BuildEarningsCsv(EarningsReportPayload report)
        {
            var sb = new StringBuilder();
            sb.AppendLine("SP Logistics Taxi - Earnings Report");
            sb.AppendLine($"From,{report.From:yyyy-MM-dd}");
            sb.AppendLine($"To,{report.To:yyyy-MM-dd}");
            sb.AppendLine($"Group By,{report.GroupBy}");
            sb.AppendLine($"Company Total,{report.CompanyTotal.ToString(CultureInfo.InvariantCulture)}");
            sb.AppendLine($"Trip Count,{report.TripCount}");
            sb.AppendLine();

            sb.AppendLine("Period,Trips,Revenue");
            foreach (var row in report.Series)
            {
                sb.AppendLine($"{row.Period},{row.TripCount},{row.TotalFare.ToString(CultureInfo.InvariantCulture)}");
            }

            sb.AppendLine();
            sb.AppendLine("Driver,Trips,Revenue");
            foreach (var row in report.ByDriver)
            {
                var name = row.DriverName.Replace(',', ' ');
                sb.AppendLine($"{name},{row.TripCount},{row.TotalFare.ToString(CultureInfo.InvariantCulture)}");
            }

            return sb.ToString();
        }

        private sealed record EarningsReportPayload(
            DateTime From,
            DateTime To,
            string GroupBy,
            decimal CompanyTotal,
            int TripCount,
            List<EarningsDriverRow> ByDriver,
            List<EarningsSeriesRow> Series);

        private sealed record EarningsDriverRow(
            Guid DriverId,
            string DriverName,
            int TripCount,
            decimal TotalFare);

        private sealed record EarningsSeriesRow(
            string Period,
            int TripCount,
            decimal TotalFare);
    }
}
