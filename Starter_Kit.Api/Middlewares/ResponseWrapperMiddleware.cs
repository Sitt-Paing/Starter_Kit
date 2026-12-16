using Microsoft.AspNetCore.WebUtilities;
using Starter_Kit.Api.Common;
using Starter_Kit.Api.Common.Extensions;
using System.Text.Json;

namespace Starter_Kit.Api.Middlewares;

public class ResponseWrapperMiddleware(RequestDelegate next)
{
    private static readonly string[] ExcludedPaths = ["/openapi", "/docs", "/scalar", "/swagger"];

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        if (ExcludedPaths.Any(p => context.Request.Path.StartsWithSegments(p, StringComparison.OrdinalIgnoreCase)))
        {
            await next(context);
            return;
        }

        Stream originalBody = context.Response.Body;
        using MemoryStream memoryStream = new();
        context.Response.Body = memoryStream;

        try
        {
            await next(context);

            memoryStream.Seek(0, SeekOrigin.Begin);

            int statusCode = context.Response.StatusCode;
            string? contentType = context.Response.ContentType;

            bool isNoBodyStatus = statusCode is StatusCodes.Status204NoContent or StatusCodes.Status304NotModified;
            bool isJson = contentType is not null &&
                          contentType.Contains("json", StringComparison.OrdinalIgnoreCase);
            bool isPlainText = contentType is not null &&
                               contentType.Contains("text/plain", StringComparison.OrdinalIgnoreCase);

            // Skip 204/304 or non-JSON/non-text responses (e.g., file downloads, images, HTML)
            if (isNoBodyStatus || (!isJson && !isPlainText && memoryStream.Length > 0))
            {
                context.Response.Body = originalBody;
                if (!isNoBodyStatus)
                {
                    await memoryStream.CopyToAsync(originalBody);
                }
                return;
            }

            string bodyText = await new StreamReader(memoryStream).ReadToEndAsync();
            string? customMessage = context.Items[HttpContextExtensions.ResponseMessageKey] as string;
            bool isSuccess = statusCode is >= 200 and < 300;

            (object? data, string message) = ParseBody(bodyText, isJson, isPlainText, isSuccess, statusCode, customMessage);

            ApiResponse wrapped = new()
            {
                Success = isSuccess,
                Code = statusCode,
                Data = data,
                Message = message
            };

            string wrappedJson = JsonSerializer.Serialize(wrapped, JsonOptions);

            context.Response.Body = originalBody;
            context.Response.ContentType = "application/json; charset=utf-8";
            context.Response.ContentLength = null;
            await context.Response.WriteAsync(wrappedJson);
        }
        finally
        {
            context.Response.Body = originalBody;
        }
    }

    private static (object? Data, string Message) ParseBody(
        string bodyText,
        bool isJson,
        bool isPlainText,
        bool isSuccess,
        int statusCode,
        string? customMessage)
    {
        string fallback = customMessage ?? GetDefaultMessage(statusCode);

        if (string.IsNullOrWhiteSpace(bodyText))
        {
            return (null, fallback);
        }

        if (isPlainText)
        {
            return (null, customMessage ?? bodyText);
        }

        if (isJson)
        {
            JsonElement element = JsonSerializer.Deserialize<JsonElement>(bodyText);

            if (element.ValueKind == JsonValueKind.String)
            {
                return (null, customMessage ?? element.GetString() ?? fallback);
            }

            // ASP.NET Core ValidationProblemDetails / ProblemDetails (4xx/5xx)
            if (!isSuccess && element.ValueKind == JsonValueKind.Object)
            {
                string? title = element.TryGetProperty("title", out JsonElement titleProp)
                    ? titleProp.GetString()
                    : null;

                object? errorData = element.TryGetProperty("errors", out JsonElement errorsProp)
                    ? errorsProp
                    : element;

                return (errorData, customMessage ?? title ?? fallback);
            }

            return (element, fallback);
        }

        return (bodyText, fallback);
    }

    private static string GetDefaultMessage(int statusCode) => statusCode switch
    {
        StatusCodes.Status200OK => "Success",
        StatusCodes.Status201Created => "Created successfully.",
        StatusCodes.Status400BadRequest => "Bad request.",
        StatusCodes.Status401Unauthorized => "Unauthorized.",
        StatusCodes.Status403Forbidden => "Forbidden.",
        StatusCodes.Status404NotFound => "Not found.",
        StatusCodes.Status409Conflict => "Conflict.",
        StatusCodes.Status500InternalServerError => "An unexpected error occurred. Please try again later.",
        _ => statusCode is >= 200 and < 300
            ? "Success"
            : ReasonPhrases.GetReasonPhrase(statusCode) is { Length: > 0 } phrase ? phrase : "Request failed."
    };
}
