namespace Starter_Kit.Api.Common.Extensions;

public static class HttpContextExtensions
{
    public const string ResponseMessageKey = "ApiResponseMessage";

    public static void SetResponseMessage(this HttpContext context, string message)
    {
        context.Items[ResponseMessageKey] = message;
    }
}
