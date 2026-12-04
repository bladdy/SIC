using System.ComponentModel.DataAnnotations;

namespace SIC.Shared.Entities;

public class PdfFile
{
    public int Id { get; set; }

    // Nombre original del archivo, con el que se muestra al usuario
    [Required]
    [MaxLength(260)]
    public string FileName { get; set; } = string.Empty;

    // Nombre físico con el que se guarda en el FTP
    [Required]
    [MaxLength(260)]
    public string StoredFileName { get; set; } = string.Empty;

    // Ruta/URL que devuelve el FTP al subir el archivo
    [Required]
    [MaxLength(500)]
    public string Url { get; set; } = string.Empty;

    public DateTime UploadedAt { get; set; } = DateTime.UtcNow;

    public string UserId { get; set; } = string.Empty;

    public User? User { get; set; }
}
