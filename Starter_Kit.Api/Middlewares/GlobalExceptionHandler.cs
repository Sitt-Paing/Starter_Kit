using Microsoft.EntityFrameworkCore;
using Starter_Kit.Api.Common;
using System.Text.Json;

namespace Starter_Kit.Api.Middlewares;

public class GlobalExceptionHandler(
    RequestDelegate next,
    ILogger<GlobalExceptionHandler> logger)
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    public async Task InvokeAsync(HttpContext context)
    {
        try
        {
            await next(context);
        }
        catch (Exception ex)
        {
            logger.LogError(ex, "TraceId: {TraceId} | Unhandled exception: {Message}", context.TraceIdentifier, ex.Message);
            await HandleExceptionAsync(context, ex);
        }
    }

    private static async Task HandleExceptionAsync(HttpContext context, Exception ex)
    {
        if (context.Response.HasStarted)
        {
            return;
        }

        (int statusCode, string message) = ex switch
        {
            KeyNotFoundException => (
                StatusCodes.Status404NotFound,
                string.IsNullOrWhiteSpace(ex.Message) ? "The requested resource was not found." : ex.Message),
            ArgumentException => (
                StatusCodes.Status400BadRequest,
                string.IsNullOrWhiteSpace(ex.Message) ? "Invalid request." : ex.Message),
            UnauthorizedAccessException => (
                StatusCodes.Status401Unauthorized,
                string.IsNullOrWhiteSpace(ex.Message) ? "You are not authorized to access this resource." : ex.Message),
            DbUpdateConcurrencyException => (
                StatusCodes.Status409Conflict,
                "The record was modified by another user. Please refresh and try again."),
            DbUpdateException => (
                StatusCodes.Status409Conflict,
                "Unable to save changes due to a data conflict."),
            TimeoutException => (
                StatusCodes.Status504GatewayTimeout,
                "The request timed out. Please try again."),
            _ => (
                StatusCodes.Status500InternalServerError,
                "An unexpected error occurred. Please try again later.")
        };

        context.Response.Clear();
        context.Response.ContentType = "application/json; charset=utf-8";
        context.Response.StatusCode = statusCode;

        ApiResponse response = new()
        {
            Success = false,
            Code = statusCode,
            Data = null,
            Message = message
        };

        await context.Response.WriteAsync(JsonSerializer.Serialize(response, JsonOptions));
    }
}
