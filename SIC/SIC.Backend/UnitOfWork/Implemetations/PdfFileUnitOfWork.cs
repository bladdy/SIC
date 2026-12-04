using SIC.Backend.Repositories.Interfaces;
using SIC.Backend.UnitOfWork.Interfaces;
using SIC.Shared.Entities;
using SIC.Shared.Response;

namespace SIC.Backend.UnitOfWork.Implemetations;

public class PdfFileUnitOfWork : GenericUnitOfWork<PdfFile>, IPdfFileUnitOfWork
{
    private readonly IPdfFileRepository _repository;

    public PdfFileUnitOfWork(IGenericRepository<PdfFile> genericRepository, IPdfFileRepository repository)
        : base(genericRepository)
    {
        _repository = repository;
    }

    public async Task<ActionResponse<IEnumerable<PdfFile>>> GetByUserIdAsync(string userId) => await _repository.GetByUserIdAsync(userId);

    public async Task<ActionResponse<PdfFile>> GetByUserAndIdAsync(int id, string userId) => await _repository.GetByUserAndIdAsync(id, userId);
}
