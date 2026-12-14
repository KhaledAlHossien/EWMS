namespace Application.Common
{
    /// <summary>
    /// وسيط بين ZipArchive والاستجابة: ZipArchive في .NET 10 يكتب بعض السجلات الصغيرة متزامناً حتى بواجهته غير المتزامنة
    /// (واصف البيانات بعد كل ملف، ورؤوس قصيرة)، وKestrel يرفض الكتابة المتزامنة. فتُحفظ تلك البايتات القليلة في الذاكرة
    /// وتُرسل مع الكتابة غير المتزامنة التالية أو عند Flush — ومحتوى الملفات نفسه يمر غير متزامن دون تخزين.
    /// </summary>
    public sealed class AsyncOutputStream(Stream inner) : Stream
    {
        private readonly MemoryStream _pending = new();

        /// <summary>أكبر ما احتُفظ به في الذاكرة دفعة واحدة (للاختبار)</summary>
        public long PeakPending { get; private set; }

        public override bool CanRead => false;
        public override bool CanSeek => false;
        public override bool CanWrite => true;
        public override long Length => throw new NotSupportedException();
        public override long Position { get => throw new NotSupportedException(); set => throw new NotSupportedException(); }
        public override int Read(byte[] buffer, int offset, int count) => throw new NotSupportedException();
        public override long Seek(long offset, SeekOrigin origin) => throw new NotSupportedException();
        public override void SetLength(long value) => throw new NotSupportedException();

        public override void Write(byte[] buffer, int offset, int count) => Write(buffer.AsSpan(offset, count));

        public override void Write(ReadOnlySpan<byte> buffer)
        {
            _pending.Write(buffer);
            PeakPending = Math.Max(PeakPending, _pending.Length);
        }

        public override async ValueTask WriteAsync(ReadOnlyMemory<byte> buffer, CancellationToken ct = default)
        {
            await SendPendingAsync(ct);
            await inner.WriteAsync(buffer, ct);
        }

        public override Task WriteAsync(byte[] buffer, int offset, int count, CancellationToken ct) =>
            WriteAsync(buffer.AsMemory(offset, count), ct).AsTask();

        /// <summary>المتزامن لا يرسل شيئاً: ما تجمّع يُرسل مع FlushAsync</summary>
        public override void Flush() { }

        public override async Task FlushAsync(CancellationToken ct)
        {
            await SendPendingAsync(ct);
            await inner.FlushAsync(ct);
        }

        private async Task SendPendingAsync(CancellationToken ct)
        {
            if (_pending.Length == 0) return;
            await inner.WriteAsync(_pending.GetBuffer().AsMemory(0, (int)_pending.Length), ct);
            _pending.SetLength(0);
        }
    }
}
