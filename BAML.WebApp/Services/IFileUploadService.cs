using Microsoft.AspNetCore.Components.Forms;

namespace BAML.WebApp.Services;

public interface IFileUploadService
{
    void Initialize(InputFile fileInputRef, Func<Stream, string, string, Task> onFileSelected);
    void TriggerFileInput();
}