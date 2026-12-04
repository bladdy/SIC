using SIC.Shared.Entities;
using SIC.Shared.Response;

namespace SIC.Backend.Repositories.Interfaces;

public interface IPdfFileRepository : IGenericRepository<PdfFile>
{
    Task<ActionResponse<IEnumerable<PdfFile>>> GetByUserIdAsync(string userId);
    Task<ActionResponse<PdfFile>> GetByUserAndIdAsync(int id, string userId);
}
