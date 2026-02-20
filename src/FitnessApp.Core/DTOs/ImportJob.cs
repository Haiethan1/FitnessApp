using FitnessApp.Core.Entities;

namespace FitnessApp.Core.DTOs;

public class ImportJob
{
    public Guid UserId { get; set; }
    public WorkoutSource Source { get; set; }
    public byte[] FileData { get; set; } = [];
    public string FileName { get; set; } = string.Empty;
}
