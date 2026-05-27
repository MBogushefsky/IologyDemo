using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Net.Http.Headers;

namespace IologyDemo.Api.Filters;

// Forces `Cache-Control: no-store` + `Pragma: no-cache` on every response from the controller it's
// applied to. Critical for auth endpoints — keeps tokens, refresh tokens, and identity payloads out
// of any intermediary or browser cache.
[AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
public sealed class NoStoreCacheAttribute : ActionFilterAttribute
{
    public override void OnResultExecuting(ResultExecutingContext context)
    {
        ArgumentNullException.ThrowIfNull(context);
        context.HttpContext.Response.Headers[HeaderNames.CacheControl] = "no-store, no-cache, must-revalidate";
        context.HttpContext.Response.Headers[HeaderNames.Pragma] = "no-cache";
        context.HttpContext.Response.Headers[HeaderNames.Expires] = "0";
        base.OnResultExecuting(context);
    }
}
