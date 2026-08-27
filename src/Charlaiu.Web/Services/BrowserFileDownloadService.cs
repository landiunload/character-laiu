using System.Text;
using Microsoft.JSInterop;

namespace Charlaiu.Web.Services;

/// <summary>Скачивание файлов средствами браузера через небольшую JavaScript-обёртку.</summary>
public sealed class BrowserFileDownloadService(IJSRuntime javascriptRuntime)
{
    /// <summary>Передаёт текстовое содержимое браузеру как скачиваемый файл.</summary>
    public async Task DownloadTextFileAsync(string fileName, string contentType, string textContent)
    {
        var contentBytes = Encoding.UTF8.GetBytes(textContent);
        await using var contentStream = new MemoryStream(contentBytes, writable: false);
        using var streamReference = new DotNetStreamReference(contentStream);

        // Поток не раздувается base64 на треть и не создаёт в JavaScript
        // промежуточную бинарную строку размером со весь экспорт.
        await javascriptRuntime.InvokeVoidAsync(
            "charlaiuInterop.downloadFile", fileName, contentType, streamReference);
    }
}
