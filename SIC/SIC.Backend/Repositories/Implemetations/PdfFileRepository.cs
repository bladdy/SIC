using Microsoft.EntityFrameworkCore;
using SIC.Backend.Data;
using SIC.Backend.Repositories.Interfaces;
using SIC.Shared.Entities;
using SIC.Shared.Response;

namespace SIC.Backend.Repositories.Implemetations;

public class PdfFileRepository : GenericRepository<PdfFile>, IPdfFileRepository
{
    private readonly DataContext _context;

    public PdfFileRepository(DataContext context) : base(context)
    {
        _context = context;
    }

    public async Task<ActionResponse<IEnumerable<PdfFile>>> GetByUserIdAsync(string userId)
    {
        var files = await _context.PdfFiles
            .Where(x => x.UserId == userId)
            .OrderByDescending(x => x.UploadedAt)
            .ToListAsync();

        return new ActionResponse<IEnumerable<PdfFile>>
        {
            Success = true,
            Result = files
        };
    }

    public async Task<ActionResponse<PdfFile>> GetByUserAndIdAsync(int id, string userId)
    {
        var file = await _context.PdfFiles
            .FirstOrDefaultAsync(x => x.Id == id && x.UserId == userId);

        if (file is null)
        {
            return new ActionResponse<PdfFile>
            {
                Message = "El archivo no existe."
            };
        }

        return new ActionResponse<PdfFile>
        {
            Success = true,
            Result = file
        };
    }
}
