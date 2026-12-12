namespace Neradio.UI.Tests;

// The system's file picker and save dialog: it picks Next, or nothing when it's null, as when the user
// cancels; with FailsRead set, the picked file's read throws as a cloud file's does offline. The save
// dialog gives Target, or nothing when it's null.
internal sealed class FakeListPicker : IListFilePicker
{
    public (string Name, byte[] Content)? Next { get; set; }

    public bool FailsRead { get; set; }

    // The picked file can't be opened at all.
    public bool FailsOpen { get; set; }

    public FakeListTarget? Target { get; set; }

    public int Opened { get; private set; }

    public string? SuggestedName { get; private set; }

    public Task<(string Name, Stream Content)?> PickAsync()
    {
        Opened++;
        if (Next is not { } file)
            return Task.FromResult<(string, Stream)?>(null);
        if (FailsOpen)
            throw new IOException("The file can't be opened.");
        Stream content = FailsRead ? new FailingStream() : new MemoryStream(file.Content);
        return Task.FromResult<(string, Stream)?>((file.Name, content));
    }

    public Task<IListTarget?> ChooseTargetAsync(string suggestedName)
    {
        SuggestedName = suggestedName;
        return Task.FromResult<IListTarget?>(Target);
    }

    private sealed class FailingStream : MemoryStream
    {
        public override ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default) =>
            ValueTask.FromException<int>(new IOException("The cloud file isn't available."));
    }
}

// A file the save dialog chose. With FailsWrite set, a write throws partway, as on a full disk.
internal sealed class FakeListTarget(bool isNew = true) : IListTarget
{
    private readonly Written _written = new();

    public bool IsNew { get; } = isNew;

    public bool FailsWrite { get; set; }

    public bool IsDeleted { get; private set; }

    public byte[] Content => _written.Content;

    public Task<Stream> OpenWriteAsync()
    {
        _written.Fails = FailsWrite;
        return Task.FromResult<Stream>(_written);
    }

    public Task DeleteAsync()
    {
        IsDeleted = true;
        return Task.CompletedTask;
    }

    // Keeps what was written after it's closed.
    private sealed class Written : MemoryStream
    {
        public bool Fails { get; set; }

        public byte[] Content { get; private set; } = [];

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            var bytes = buffer.ToArray();
            Write(bytes, 0, bytes.Length);
        }

        public override void Write(byte[] buffer, int offset, int count)
        {
            if (Fails)
                throw new IOException("The disk is full.");
            base.Write(buffer, offset, count);
        }

        public override ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken cancellationToken = default)
        {
            Write(buffer.Span);
            return ValueTask.CompletedTask;
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken cancellationToken)
        {
            Write(buffer.AsSpan(offset, count));
            return Task.CompletedTask;
        }

        protected override void Dispose(bool disposing)
        {
            Content = ToArray();
            base.Dispose(disposing);
        }
    }
}
