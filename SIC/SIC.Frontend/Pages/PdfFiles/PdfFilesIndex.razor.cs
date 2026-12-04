using CurrieTechnologies.Razor.SweetAlert2;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components;
using Microsoft.AspNetCore.Components.Forms;
using Microsoft.JSInterop;
using SIC.Frontend.Repositories;
using SIC.Shared.DTOs;
using System.Net.Http.Headers;

namespace SIC.Frontend.Pages.PdfFiles;

[Authorize(Roles = "Admin,WeddingPlanner")]
public partial class PdfFilesIndex
{
    private const long MaxFileSize = 10 * 1024 * 1024;

    [Inject] private IRepository repository { get; set; } = default!;
    [Inject] private SweetAlertService sweetAlertService { get; set; } = default!;
    [Inject] private IJSRuntime JS { get; set; } = default!;

    public List<PdfFileDTO>? Files { get; set; }

    private bool IsUploading;
    private int uploadKey;

    private bool IsConfirmVisible;
    private string ConfirmMessage = string.Empty;
    private PdfFileDTO? _pendingDelete;

    protected override async Task OnInitializedAsync()
    {
        await base.OnInitializedAsync();
        await LoadFiles();
    }

    private async Task LoadFiles()
    {
        var response = await repository.GetAsync<List<PdfFileDTO>>("api/PdfFiles/mine");

        if (response.Error)
        {
            var message = await response.GetErrorMessageAsync() ?? "No se pudieron cargar los archivos.";
            await sweetAlertService.FireAsync("Error", message, SweetAlertIcon.Error);
            Files = new();
            return;
        }

        Files = response.Response ?? new();
    }

    private async Task HandleFileSelected(InputFileChangeEventArgs e)
    {
        var file = e.File;

        if (file is null)
            return;

        if (!file.Name.EndsWith(".pdf", StringComparison.OrdinalIgnoreCase))
        {
            await sweetAlertService.FireAsync("Archivo no válido", "Solo se permiten archivos PDF.", SweetAlertIcon.Warning);
            uploadKey++;
            return;
        }

        if (file.Size > MaxFileSize)
        {
            await sweetAlertService.FireAsync("Archivo demasiado grande", "El archivo supera el límite de 10 MB.", SweetAlertIcon.Warning);
            uploadKey++;
            return;
        }

        try
        {
            IsUploading = true;

            using var content = new MultipartFormDataContent();
            var stream = file.OpenReadStream(MaxFileSize);
            var streamContent = new StreamContent(stream);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue(
                string.IsNullOrWhiteSpace(file.ContentType) ? "application/pdf" : file.ContentType);

            content.Add(streamContent, "file", file.Name);

            var response = await repository.PostMultipartAsync<PdfFileDTO>("api/PdfFiles/upload", content);

            if (response.Error)
            {
                var message = await response.GetErrorMessageAsync() ?? "No se pudo subir el archivo.";
                await sweetAlertService.FireAsync("Error", message, SweetAlertIcon.Error);
                return;
            }

            await sweetAlertService.FireAsync("Archivo subido", "El PDF se subió correctamente.", SweetAlertIcon.Success);
            await LoadFiles();
        }
        catch (IOException)
        {
            await sweetAlertService.FireAsync("Archivo demasiado grande", "El archivo supera el límite de 10 MB.", SweetAlertIcon.Warning);
        }
        catch (Exception)
        {
            await sweetAlertService.FireAsync("Error", "Ocurrió un error inesperado al subir el archivo.", SweetAlertIcon.Error);
        }
        finally
        {
            IsUploading = false;
            uploadKey++;
        }
    }

    private async Task ViewFile(PdfFileDTO file)
    {
        if (string.IsNullOrWhiteSpace(file.Url))
            return;

        await JS.InvokeVoidAsync("window.open", file.Url, "_blank");
    }

    private async Task CopyUrl(PdfFileDTO file)
    {
        if (string.IsNullOrWhiteSpace(file.Url))
            return;

        await JS.InvokeVoidAsync("navigator.clipboard.writeText", file.Url);
        await sweetAlertService.FireAsync("URL copiada", "La URL del archivo se copió al portapapeles.", SweetAlertIcon.Success);
    }

    private void ConfirmDelete(PdfFileDTO file)
    {
        _pendingDelete = file;
        ConfirmMessage = $"Se eliminará el archivo '{file.FileName}'. Esta acción no se puede deshacer.";
        IsConfirmVisible = true;
    }

    private Task OnConfirmVisibleChanged(bool visible)
    {
        IsConfirmVisible = visible;

        if (!visible)
            _pendingDelete = null;

        return Task.CompletedTask;
    }

    private async Task ExecutePendingDelete()
    {
        if (_pendingDelete is null)
            return;

        var file = _pendingDelete;
        _pendingDelete = null;

        var response = await repository.DeleteAsync<PdfFileDTO>($"api/PdfFiles/{file.Id}");

        if (response.Error)
        {
            var message = await response.GetErrorMessageAsync() ?? "No se pudo eliminar el archivo.";
            await sweetAlertService.FireAsync("Error", message, SweetAlertIcon.Error);
            return;
        }

        await sweetAlertService.FireAsync("Eliminado", "El archivo fue borrado correctamente.", SweetAlertIcon.Success);
        await LoadFiles();
    }

    private static DateTime ToLocalDateTime(DateTime value) =>
        DateTime.SpecifyKind(value, DateTimeKind.Utc).ToLocalTime();
}
