namespace Project333.PvpServer.Security;

public static class HttpProtection
{
    public static async Task InvokeAsync(HttpContext context, RequestDelegate next)
    {
        context.Response.OnStarting(() =>
        {
            context.Response.Headers.CacheControl = "no-store";
            context.Response.Headers["X-Content-Type-Options"] = "nosniff";
            return Task.CompletedTask;
        });
        try
        {
            await next(context);
        }
        catch (AccountLimitExceeded ex) when (!context.Response.HasStarted)
        {
            await Project333RateLimiting.WriteRejectionAsync(context, ex.RetryAfterSeconds, context.RequestAborted);
        }
        catch (OperationCanceledException) when (context.RequestAborted.IsCancellationRequested)
        {
            context.Abort();
        }
        catch (Exception ex)
        {
            // Neither raw URLs / headers nor exception details belong in logs or client responses.
            Console.Error.WriteLine($"[http] {context.TraceIdentifier} {ex.GetType().Name}");
            if (context.Response.HasStarted)
            {
                context.Abort();
                return;
            }
            var status = ex switch
            {
                BadHttpRequestException bad => bad.StatusCode,
                System.Text.Json.JsonException => 400,
                _ => 500
            };
            context.Response.Clear();
            context.Response.StatusCode = status;
            var code = status switch { 413 => "request_too_large", 400 => "invalid_request", _ => "server_error" };
            var message = status >= 500 ? "Service temporarily unavailable." : "Invalid request.";
            await context.Response.WriteAsJsonAsync(new { Error = new { Code = code, Message = message } });
        }
    }
}
