using Application.Interfaces.Common;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Infrastructure.Persistence.Data
{
    /// <summary>
    /// يجمع مجالات ما حُفظ خلال الطلب الواحد (أو دورة العامل في الخلفية) ومفاتيح سجلاته، ويبثّها مرة واحدة عند نهايته
    /// (Dispose للنطاق): بعد اكتمال المعاملات كلها، فلا تعيد الصفحات التحميل قبل أن تصبح البيانات الجديدة مقروءة،
    /// وعدة حفظات في الطلب نفسه = بثّ واحد.
    /// </summary>
    public sealed class DataChangeCollector : IDisposable, IAsyncDisposable
    {
        /// <summary>ترويسة يرسلها كل تبويب من الواجهة بمعرّفه، ليتجاهل البث الناتج عن طلباته هو</summary>
        public const string OriginHeader = "X-Client-Id";

        /// <summary>أكثر من هذا من المفاتيح في الطلب الواحد = بثّ بلا مفاتيح (كل صفحة في المجال تعيد التحميل)</summary>
        public const int MaxKeys = 300;

        private readonly IDataChangePublisher? _publisher;
        private readonly IHttpContextAccessor? _http;
        private readonly ILogger<DataChangeCollector>? _logger;
        private readonly object _lock = new();
        private readonly HashSet<string> _topics = [];
        /// <summary>null = بعض التغييرات بلا مفاتيح معروفة</summary>
        private HashSet<string>? _keys = [];
        private string? _origin;
        private bool _published;

        public DataChangeCollector(IDataChangePublisher? publisher = null, IHttpContextAccessor? http = null, ILogger<DataChangeCollector>? logger = null)
        {
            _publisher = publisher;
            _http = http;
            _logger = logger;
        }

        /// <param name="keys">مفاتيح «Type:Id» لهذه الدفعة، أو null إن لم تُعرف كلها</param>
        public void Add(IEnumerable<string> topics, IEnumerable<string>? keys)
        {
            lock (_lock)
            {
                var before = _topics.Count;
                _topics.UnionWith(topics);
                // المصدر يُقرأ أثناء الطلب (عند نهاية النطاق قد لا يكون الطلب متاحاً)
                if (_topics.Count > before && _origin == null) _origin = ReadOrigin();
                if (keys == null) _keys = null;
                else if (_keys != null)
                {
                    _keys.UnionWith(keys);
                    if (_keys.Count > MaxKeys) _keys = null;
                }
            }
        }

        private string? ReadOrigin()
        {
            var value = _http?.HttpContext?.Request.Headers[OriginHeader].ToString();
            // معرّف قصير من حروف وأرقام وشرطات فقط — أي شيء آخر يُهمل
            return !string.IsNullOrEmpty(value) && value.Length <= 64 && value.All(c => char.IsAsciiLetterOrDigit(c) || c == '-') ? value : null;
        }

        private Task PublishAsync()
        {
            DataChange change;
            lock (_lock)
            {
                if (_published || _topics.Count == 0 || _publisher == null) return Task.CompletedTask;
                _published = true;
                change = new DataChange([.. _topics], _keys == null ? null : [.. _keys], _origin);
            }
            return SafePublishAsync(change);
        }

        private async Task SafePublishAsync(DataChange change)
        {
            try { await _publisher!.PublishAsync(change); }
            catch (Exception ex) { _logger?.LogWarning(ex, "تعذر بثّ تغيّر البيانات لحظياً ({Topics})", string.Join(",", change.Topics)); }
        }

        public ValueTask DisposeAsync() => new(PublishAsync());

        /// <summary>نطاق أُغلق بـ using عادي (العامل في الخلفية): البث يكمل وحده بلا انتظار</summary>
        public void Dispose() => _ = PublishAsync();
    }
}
