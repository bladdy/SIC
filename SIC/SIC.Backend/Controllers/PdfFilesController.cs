using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SIC.Backend.Services;
using SIC.Backend.UnitOfWork.Interfaces;
using SIC.Shared.DTOs;
using SIC.Shared.Entities;
using System.Security.Claims;

namespace SIC.Backend.Controllers;

[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = "Admin,WeddingPlanner", AuthenticationSchemes = JwtBearerDefaults.AuthenticationScheme)]
public class PdfFilesController : ControllerBase
{
    private const long MaxFileSize = 10 * 1024 * 1024;
    private const string Folder = "Pdfs";

    private readonly IPdfFileUnitOfWork _pdfFileUnitOfWork;
    private readonly FtpStorageService _ftp;

    public PdfFilesController(IPdfFileUnitOfWork pdfFileUnitOfWork, FtpStorageService ftp)
    {
        _pdfFileUnitOfWork = pdfFileUnitOfWork;
        _ftp = ftp;
    }

    [HttpPost("upload")]
    [Consumes("multipart/form-data")]
    public async Task<IActionResult> Upload(IFormFile file)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        if (file is null || file.Length == 0)
            return BadRequest("No se envió ningún archivo.");

        if (file.Length > MaxFileSize)
            return BadRequest("El archivo supera el límite de 10 MB.");

        if (!string.Equals(Path.GetExtension(file.FileName), ".pdf", StringComparison.OrdinalIgnoreCase))
            return BadRequest("Solo se permiten archivos PDF.");

        var contentType = file.ContentType ?? string.Empty;

        if (!string.IsNullOrWhiteSpace(contentType)
            && !contentType.Equals("application/pdf", StringComparison.OrdinalIgnoreCase)
            && !contentType.Equals("application/octet-stream", StringComparison.OrdinalIgnoreCase))
            return BadRequest("El archivo no es un PDF válido.");

        var storedFileName = $"{Guid.NewGuid():N}.pdf";

        try
        {
            using var stream = file.OpenReadStream();

            var url = await _ftp.UploadPdfAsync(stream, Folder, storedFileName);

            if (string.IsNullOrWhiteSpace(url))
                return BadRequest("No se pudo subir el archivo al almacenamiento.");

            var entity = new PdfFile
            {
                FileName = Path.GetFileName(file.FileName),
                StoredFileName = storedFileName,
                Url = url,
                UploadedAt = DateTime.UtcNow,
                UserId = userId
            };

            var response = await _pdfFileUnitOfWork.AddAsync(entity);

            if (!response.Success || response.Result is null)
            {
                await DeleteFtpFileSafeAsync(storedFileName);
                return BadRequest(response.Message ?? "No se pudo guardar el archivo.");
            }

            return Ok(ToDto(response.Result));
        }
        catch (Exception ex)
        {
            await DeleteFtpFileSafeAsync(storedFileName);
            return BadRequest(ex.Message);
        }
    }

    [HttpGet("mine")]
    public async Task<IActionResult> GetMine()
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var response = await _pdfFileUnitOfWork.GetByUserIdAsync(userId);

        if (!response.Success)
            return BadRequest(response.Message);

        var files = response.Result?.Select(ToDto).ToList() ?? new List<PdfFileDTO>();

        return Ok(files);
    }

    [HttpDelete("{id:int}")]
    public async Task<IActionResult> Delete(int id)
    {
        var userId = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (string.IsNullOrWhiteSpace(userId))
            return Unauthorized();

        var response = await _pdfFileUnitOfWork.GetByUserAndIdAsync(id, userId);

        if (!response.Success || response.Result is null)
            return NotFound(response.Message ?? "El archivo no existe.");

        await DeleteFtpFileSafeAsync(response.Result.StoredFileName);

        var deleteResponse = await _pdfFileUnitOfWork.DeleteAsync(id);

        if (!deleteResponse.Success)
            return BadRequest(deleteResponse.Message);

        return Ok(true);
    }

    private async Task DeleteFtpFileSafeAsync(string storedFileName)
    {
        try
        {
            await _ftp.DeleteFileAsync(Folder, storedFileName);
        }
        catch (Exception ex)
        {
            Console.WriteLine($"No se pudo eliminar el archivo FTP '{storedFileName}': {ex.Message}");
        }
    }

    private static PdfFileDTO ToDto(PdfFile file) => new()
    {
        Id = file.Id,
        FileName = file.FileName,
        Url = file.Url,
        UploadedAt = file.UploadedAt
    };
}
