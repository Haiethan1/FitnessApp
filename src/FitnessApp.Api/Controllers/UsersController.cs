using FitnessApp.Infrastructure.Data;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace FitnessApp.Api.Controllers;

[ApiController]
[Route("api/users")]
public class UsersController : ControllerBase
{
    private readonly AppDbContext _db;

    public UsersController(AppDbContext db)
    {
        _db = db;
    }

    /// <summary>
    /// Returns the current user. Single-user MVP: always returns the first user that has
    /// a Strava token (i.e. has completed OAuth). Returns 404 if nobody has connected yet.
    /// </summary>
    [HttpGet("me")]
    public async Task<IActionResult> GetMe()
    {
        var user = await _db.Users
            .Where(u => _db.StravaTokens.Any(t => t.UserId == u.Id))
            .Select(u => new { u.Id, u.DisplayName, u.Email, u.CreatedAt })
            .FirstOrDefaultAsync();

        if (user is null)
            return NotFound(new { error = "No connected user found. Complete Strava OAuth first." });

        return Ok(user);
    }
}
