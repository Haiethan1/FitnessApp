using FitnessApp.Core.DTOs;

namespace FitnessApp.Infrastructure.Import;

public interface IImportService
{
    Task<ImportResult> ImportAsync(Stream fileStream, Guid userId);
}
