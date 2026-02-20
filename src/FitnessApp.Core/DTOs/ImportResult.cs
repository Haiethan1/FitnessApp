namespace FitnessApp.Core.DTOs;

public class ImportResult
{
    public int WorkoutsCreated { get; set; }
    public List<string> Errors { get; set; } = [];
}
