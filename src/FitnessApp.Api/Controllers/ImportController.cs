using System.Threading.Channels;
using FitnessApp.Core.DTOs;
using FitnessApp.Core.Entities;
using FitnessApp.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessApp.Api.Controllers;

[ApiController]
[Route("api/import")]
public class ImportController : ControllerBase
{
    private readonly Channel<ImportJob> _importChannel;
    private readonly AppDbContext _db;
    private readonly ILogger<ImportController> _logger;

    public ImportController(
        Channel<ImportJob> importChannel,
        AppDbContext db,
        ILogger<ImportController> logger)
    {
        _importChannel = importChannel;
        _db = db;
        _logger = logger;
    }

    /// <summary>
    /// Upload an Apple Health export.xml file for import.
    /// </summary>
    [HttpPost("apple-health")]
    [RequestSizeLimit(200_000_000)] // 200MB — Apple Health exports can be large
    public async Task<IActionResult> ImportAppleHealth([FromQuery] Guid userId, IFormFile file)
    {
        return await EnqueueImport(userId, file, WorkoutSource.AppleHealth);
    }

    /// <summary>
    /// Upload a GPX file for import.
    /// </summary>
    [HttpPost("gpx")]
    [RequestSizeLimit(50_000_000)] // 50MB
    public async Task<IActionResult> ImportGpx([FromQuery] Guid userId, IFormFile file)
    {
        return await EnqueueImport(userId, file, WorkoutSource.GPX);
    }

    /// <summary>
    /// Upload a CSV file for import.
    /// Expected columns: date, type, duration_minutes, distance_km, elevation_gain_meters,
    /// calories, avg_heart_rate, max_heart_rate, notes
    /// </summary>
    [HttpPost("csv")]
    [RequestSizeLimit(10_000_000)] // 10MB
    public async Task<IActionResult> ImportCsv([FromQuery] Guid userId, IFormFile file)
    {
        return await EnqueueImport(userId, file, WorkoutSource.CSV);
    }

    private async Task<IActionResult> EnqueueImport(Guid userId, IFormFile file, WorkoutSource source)
    {
        if (!await _db.Users.AnyAsync(u => u.Id == userId))
            return NotFound(new { error = "User not found" });

        if (file.Length == 0)
            return BadRequest(new { error = "File is empty" });

        // Read file into memory for background processing
        using var memoryStream = new MemoryStream();
        await file.CopyToAsync(memoryStream);

        var job = new ImportJob
        {
            UserId = userId,
            Source = source,
            FileData = memoryStream.ToArray(),
            FileName = file.FileName
        };

        if (!_importChannel.Writer.TryWrite(job))
            return StatusCode(503, new { error = "Import queue is full, try again later" });

        _logger.LogInformation("Enqueued {Source} import for user {UserId}: {FileName} ({Size} bytes)",
            source, userId, file.FileName, file.Length);

        return Accepted(new
        {
            message = $"{source} import queued for processing",
            fileName = file.FileName,
            fileSize = file.Length
        });
    }
}
