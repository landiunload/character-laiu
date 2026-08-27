using System.Text;
using Charlaiu.Web.Services;
using Microsoft.JSInterop;
using Xunit;

namespace Charlaiu.UnitTests;

public sealed class BrowserFileDownloadServiceTests
{
    [Fact]
    public async Task DownloadTextFileAsync_ПередаётUtf8ПотокомБезBase64()
    {
        var javascriptRuntime = new CapturingJavascriptRuntime();
        var service = new BrowserFileDownloadService(javascriptRuntime);

        await service.DownloadTextFileAsync("герой.json", "application/json", "Мири 🌊");

        Assert.Equal("charlaiuInterop.downloadFile", javascriptRuntime.Identifier);
        Assert.Equal("герой.json", javascriptRuntime.FileName);
        Assert.Equal("application/json", javascriptRuntime.ContentType);
        Assert.Equal("Мири 🌊", javascriptRuntime.TextContent);
    }

    private sealed class CapturingJavascriptRuntime : IJSRuntime
    {
        public string? Identifier { get; private set; }
        public string? FileName { get; private set; }
        public string? ContentType { get; private set; }
        public string? TextContent { get; private set; }

        public ValueTask<TValue> InvokeAsync<TValue>(string identifier, object?[]? args) =>
            CaptureAsync<TValue>(identifier, args);

        public ValueTask<TValue> InvokeAsync<TValue>(
            string identifier,
            CancellationToken cancellationToken,
            object?[]? args) => CaptureAsync<TValue>(identifier, args);

        private async ValueTask<TValue> CaptureAsync<TValue>(string identifier, object?[]? args)
        {
            Identifier = identifier;
            FileName = Assert.IsType<string>(args?[0]);
            ContentType = Assert.IsType<string>(args?[1]);
            var streamReference = Assert.IsType<DotNetStreamReference>(args?[2]);

            using var reader = new StreamReader(
                streamReference.Stream,
                Encoding.UTF8,
                detectEncodingFromByteOrderMarks: true,
                bufferSize: 1_024,
                leaveOpen: true);
            TextContent = await reader.ReadToEndAsync();

            return default!;
        }
    }
}
