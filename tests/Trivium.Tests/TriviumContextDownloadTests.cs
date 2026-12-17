using Telegram.Bot;
using Telegram.Bot.Args;
using Telegram.Bot.Exceptions;
using Telegram.Bot.Requests;
using Telegram.Bot.Requests.Abstractions;
using Telegram.Bot.Types;
using Trivium.Identifiers;
using Trivium.Testing;
using Trivium.Updates;

namespace Trivium.Tests;

public sealed class TriviumContextDownloadTests
{
    [Fact]
    public async Task DownloadFileAsync_FromFile_DownloadsIntoTheDestination()
    {
        // Arrange
        var file = CreateFile(sizeBytes: 5);
        var document = CreateDocument(sizeBytes: 5);
        var client = new RecordingDownloadClient
        {
            DownloadContent = [1, 2, 3, 4, 5]
        };

        client.Inner.Enqueue(file);

        var context = CreateContext(client);
        using var destination = new MemoryStream();
        using var source = new CancellationTokenSource();

        // Act
        var actual = await context.DownloadFileAsync(document, destination, maxBytes: 10, source.Token);

        // Assert
        Assert.Same(file, actual);
        Assert.Equal([1, 2, 3, 4, 5], destination.ToArray());

        var request = Assert.IsType<GetFileRequest>(Assert.Single(client.Requests));
        Assert.Equal("file-id", request.FileId);
        Assert.Same(file, client.DownloadedFile);
        Assert.Equal(1, client.DownloadCount);
        Assert.Equal(source.Token, client.LastGetFileToken);
        Assert.Equal(source.Token, client.LastDownloadToken);
    }

    [Fact]
    public async Task DownloadFileAsync_FromFileId_DownloadsIntoTheDestination()
    {
        // Arrange
        var file = CreateFile(sizeBytes: 3);
        var client = new RecordingDownloadClient
        {
            DownloadContent = [7, 8, 9]
        };

        client.Inner.Enqueue(file);

        var context = CreateContext(client);
        using var destination = new MemoryStream();

        // Act
        var actual = await context.DownloadFileAsync("file-id", destination, maxBytes: 10, CancellationToken.None);

        // Assert
        Assert.Same(file, actual);
        Assert.Equal([7, 8, 9], destination.ToArray());
        Assert.IsType<GetFileRequest>(Assert.Single(client.Requests));
        Assert.Same(file, client.DownloadedFile);
    }

    [Fact]
    public async Task DownloadFileAsync_WhenTheServerWritesSynchronously_DownloadsTheFile()
    {
        // Arrange
        var document = CreateDocument(sizeBytes: null);
        var client = new RecordingDownloadClient
        {
            DownloadContent = [1, 2, 3, 4, 5],
            WriteSynchronously = true
        };

        client.Inner.Enqueue(CreateFile(sizeBytes: null));

        var context = CreateContext(client);
        using var destination = new MemoryStream();

        // Act
        await context.DownloadFileAsync(document, destination, maxBytes: 5, CancellationToken.None);

        // Assert
        Assert.Equal([1, 2, 3, 4, 5], destination.ToArray());
    }

    [Fact]
    public async Task DownloadFileAsync_WhenTheDeclaredSizeExceedsTheLimit_ThrowsBeforeCallingTelegram()
    {
        // Arrange
        var document = CreateDocument(sizeBytes: 11);
        var client = new RecordingDownloadClient();
        var context = CreateContext(client);
        using var destination = new MemoryStream();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.DownloadFileAsync(document, destination, maxBytes: 10, CancellationToken.None));

        // Assert
        Assert.Contains("file-id", exception.Message);
        Assert.Contains("10-byte", exception.Message);
        Assert.Empty(client.Requests);
        Assert.Equal(0, client.DownloadCount);
        Assert.Empty(destination.ToArray());
    }

    [Fact]
    public async Task DownloadFileAsync_WhenTelegramReportsAnOversizedFile_ThrowsWithoutDownloading()
    {
        // Arrange
        var document = CreateDocument(sizeBytes: null);
        var client = new RecordingDownloadClient();

        client.Inner.Enqueue(CreateFile(sizeBytes: 11));

        var context = CreateContext(client);
        using var destination = new MemoryStream();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.DownloadFileAsync(document, destination, maxBytes: 10, CancellationToken.None));

        // Assert
        Assert.Contains("10-byte", exception.Message);
        Assert.IsType<GetFileRequest>(Assert.Single(client.Requests));
        Assert.Equal(0, client.DownloadCount);
        Assert.Empty(destination.ToArray());
    }

    [Fact]
    public async Task DownloadFileAsync_WhenTheDownloadedContentExceedsTheLimit_ThrowsDuringDownload()
    {
        // Arrange
        var document = CreateDocument(sizeBytes: null);
        var client = new RecordingDownloadClient
        {
            DownloadContent = [1, 2, 3, 4, 5, 6, 7, 8, 9, 10, 11]
        };

        client.Inner.Enqueue(CreateFile(sizeBytes: null));

        var context = CreateContext(client);
        using var destination = new MemoryStream();

        // Act
        var exception = await Assert.ThrowsAsync<InvalidOperationException>(
            () => context.DownloadFileAsync(document, destination, maxBytes: 10, CancellationToken.None));

        // Assert
        Assert.Contains("10-byte", exception.Message);
        Assert.Equal(1, client.DownloadCount);
        Assert.Empty(destination.ToArray());
    }

    [Fact]
    public async Task DownloadFileAsync_WhenCancellationIsRequested_ThrowsBeforeDownloading()
    {
        // Arrange
        var document = CreateDocument(sizeBytes: null);
        var client = new RecordingDownloadClient();
        var context = CreateContext(client);
        using var destination = new MemoryStream();
        using var source = new CancellationTokenSource();

        await source.CancelAsync();

        // Act
        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => context.DownloadFileAsync(document, destination, maxBytes: 10, source.Token));

        // Assert
        Assert.Empty(client.Requests);
        Assert.Equal(0, client.DownloadCount);
    }

    [Theory]
    [InlineData(0L)]
    [InlineData(-1L)]
    public async Task DownloadFileAsync_WhenMaxBytesIsNotPositive_Throws(long maxBytes)
    {
        // Arrange
        var client = new RecordingDownloadClient();
        var context = CreateContext(client);
        using var destination = new MemoryStream();

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => context.DownloadFileAsync("file-id", destination, maxBytes, CancellationToken.None));

        // Assert
        Assert.Equal("maxBytes", exception.ParamName);
    }

    [Fact]
    public async Task DownloadFileAsync_WhenDestinationIsNotWritable_Throws()
    {
        // Arrange
        var client = new RecordingDownloadClient();
        var context = CreateContext(client);
        using var destination = new MemoryStream([1], writable: false);

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => context.DownloadFileAsync("file-id", destination, maxBytes: 10, CancellationToken.None));

        // Assert
        Assert.Equal("destination", exception.ParamName);
    }

    [Fact]
    public async Task DownloadFileAsync_WhenFileIdIsWhiteSpace_Throws()
    {
        // Arrange
        var client = new RecordingDownloadClient();
        var context = CreateContext(client);
        using var destination = new MemoryStream();

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentException>(
            () => context.DownloadFileAsync(" ", destination, maxBytes: 10, CancellationToken.None));

        // Assert
        Assert.StartsWith("fileId", exception.ParamName, StringComparison.Ordinal);
    }

    [Fact]
    public async Task DownloadFileAsync_WhenFileIsNull_Throws()
    {
        // Arrange
        var client = new RecordingDownloadClient();
        var context = CreateContext(client);
        using var destination = new MemoryStream();

        // Act
        var exception = await Assert.ThrowsAsync<ArgumentNullException>(
            () => context.DownloadFileAsync((FileBase)null!, destination, maxBytes: 10, CancellationToken.None));

        // Assert
        Assert.Equal("file", exception.ParamName);
    }

    private static TriviumContext CreateContext(ITelegramBotClient bot)
    {
        var envelope = UpdateEnvelope.Create(
            new BotId(1),
            UpdateBuilder.CreateMessage(),
            UpdateSource.InProcess,
            DateTimeOffset.UnixEpoch);

        return new TriviumContext(
            envelope,
            bot,
            new EmptyServiceProvider(),
            CancellationToken.None);
    }

    private static Document CreateDocument(long? sizeBytes)
    {
        return new Document
        {
            FileId = "file-id",
            FileUniqueId = "unique",
            FileSize = sizeBytes,
            FileName = "file.txt",
            MimeType = "text/plain"
        };
    }

    private static TGFile CreateFile(long? sizeBytes)
    {
        return new TGFile
        {
            FileId = "file-id",
            FileUniqueId = "unique",
            FileSize = sizeBytes,
            FilePath = "documents/file.txt"
        };
    }

    private sealed class EmptyServiceProvider : IServiceProvider
    {
        public object? GetService(Type serviceType)
        {
            ArgumentNullException.ThrowIfNull(serviceType);

            return null;
        }
    }

    private sealed class RecordingDownloadClient : ITelegramBotClient
    {
        internal byte[] DownloadContent { get; init; } = [];
        internal int DownloadCount { get; private set; }
        internal TGFile? DownloadedFile { get; private set; }
        internal CancellationToken LastDownloadToken { get; private set; }
        internal CancellationToken LastGetFileToken { get; private set; }
        internal IReadOnlyList<IRequest> Requests => Inner.Requests;
        internal bool WriteSynchronously { get; init; }
        internal FakeTelegramBotClient Inner { get; } = new();

        public long BotId => Inner.BotId;
        public bool LocalBotServer => Inner.LocalBotServer;

        public TimeSpan Timeout
        {
            get => Inner.Timeout;
            set => Inner.Timeout = value;
        }

        public IExceptionParser ExceptionsParser
        {
            get => Inner.ExceptionsParser;
            set => Inner.ExceptionsParser = value;
        }

        event AsyncEventHandler<ApiRequestEventArgs>? ITelegramBotClient.OnMakingApiRequest
        {
            add { }
            remove { }
        }

        event AsyncEventHandler<ApiResponseEventArgs>? ITelegramBotClient.OnApiResponseReceived
        {
            add { }
            remove { }
        }

        public Task<T> SendRequest<T>(IRequest<T> request, CancellationToken ct)
        {
            if (request is GetFileRequest)
            {
                LastGetFileToken = ct;
            }

            ct.ThrowIfCancellationRequested();

            return Inner.SendRequest(request, ct);
        }

        public Task DownloadFile(string filePath, Stream destination, CancellationToken ct)
        {
            return DownloadFile(
                new TGFile
                {
                    FilePath = filePath
                },
                destination,
                ct);
        }

        public Task DownloadFile(TGFile file, Stream destination, CancellationToken ct)
        {
            DownloadCount++;
            DownloadedFile = file;
            LastDownloadToken = ct;
            ct.ThrowIfCancellationRequested();

            if (!WriteSynchronously)
            {
                return WriteAsynchronouslyAsync(destination, ct);
            }

            WriteSynchronouslyTo(destination);

            return Task.CompletedTask;
        }

        public Task<bool> TestApi(CancellationToken ct)
        {
            return Inner.TestApi(ct);
        }

        private void WriteSynchronouslyTo(Stream destination)
        {
            destination.Write(DownloadContent);
        }

        private async Task WriteAsynchronouslyAsync(Stream destination, CancellationToken ct)
        {
            var write = destination.WriteAsync(DownloadContent, ct);
            await write;
        }
    }
}
