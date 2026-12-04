using SIC.Shared.Entities;
using SIC.Shared.Response;

namespace SIC.Backend.UnitOfWork.Interfaces;

public interface IPdfFileUnitOfWork : IGenericUnitOfWork<PdfFile>
{
    Task<ActionResponse<IEnumerable<PdfFile>>> GetByUserIdAsync(string userId);
    Task<ActionResponse<PdfFile>> GetByUserAndIdAsync(int id, string userId);
}
