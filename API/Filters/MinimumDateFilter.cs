using System.Collections;
using System.Collections.Concurrent;
using System.Reflection;
using Application.Common;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace API.Filters
{
    /// <summary>
    /// يرفض (400) أي تاريخ قبل <see cref="DateRules.MinDate"/> يصل إلى متحكم: وسيط مباشر (استعلام أو مسار) أو خاصية في
    /// كائن الطلب (JSON أو نموذج) وما فيه من قوائم وكائنات. مسجَّل مرة واحدة لكل المتحكمات، فلا يحتاج كل مدقق قاعدة.
    /// التواريخ المكتوبة نصاً تفحصها أماكنها (DateRules).
    /// </summary>
    public class MinimumDateFilter : IActionFilter
    {
        private const int MaxDepth = 6;
        private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Properties = new();

        public void OnActionExecuting(ActionExecutingContext context)
        {
            var errors = new List<object>();
            foreach (var (name, value) in context.ActionArguments)
                Visit(value, name, 0, errors);
            if (errors.Count == 0) return;
            context.Result = new BadRequestObjectResult(new
            {
                statusCode = StatusCodes.Status400BadRequest,
                message = DateRules.TooEarly(),
                errors
            });
        }

        public void OnActionExecuted(ActionExecutedContext context) { }

        private static void Visit(object? value, string path, int depth, List<object> errors)
        {
            if (value == null || depth > MaxDepth) return;
            switch (value)
            {
                case DateTime d:
                    if (DateRules.IsTooEarly(d)) errors.Add(new { property = path, message = DateRules.TooEarly() });
                    return;
                case DateOnly d:
                    if (DateRules.IsTooEarly(d)) errors.Add(new { property = path, message = DateRules.TooEarly() });
                    return;
                case string or byte[] or Stream or IFormFile or IFormFileCollection:
                    return;
                case IDictionary:
                    return;   // قيم الفلاتر وما يشبهها نصوص يفحصها مكانها
                case IEnumerable items:
                    var i = 0;
                    foreach (var item in items) Visit(item, $"{path}[{i++}]", depth + 1, errors);
                    return;
            }

            var type = value.GetType();
            // كائنات الطلب فقط (DTOs والأوامر)، لا أنواع الإطار
            if (type.IsPrimitive || type.IsEnum || type.Namespace?.StartsWith("Application.") != true) return;
            foreach (var property in Properties.GetOrAdd(type, t => t.GetProperties(BindingFlags.Public | BindingFlags.Instance)
                         .Where(p => p.CanRead && p.GetIndexParameters().Length == 0).ToArray()))
                Visit(property.GetValue(value), $"{path}.{char.ToLowerInvariant(property.Name[0])}{property.Name[1..]}", depth + 1, errors);
        }
    }
}
