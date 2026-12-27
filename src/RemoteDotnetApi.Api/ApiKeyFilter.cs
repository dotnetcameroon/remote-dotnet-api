using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace RemoteDotnetApi.Api;

public class ApiKeyOptions
{
    /// <summary>One key per consumer. Without any key, every request is refused.</summary>
    public string[] Keys { get; set; } = [];
}

/// <summary>
/// The terms of the sources forbid passing their offers on to third parties:
/// only the applications of the community, which own a key, can read them.
/// </summary>
public class ApiKeyFilter(IOptions<ApiKeyOptions> options) : IEndpointFilter
{
    public const string HeaderName = "X-Api-Key";

    public async ValueTask<object?> InvokeAsync(EndpointFilterInvocationContext context, EndpointFilterDelegate next)
    {
        var provided = Hash(context.HttpContext.Request.Headers[HeaderName].ToString());
        var isValid = options.Value.Keys
            .Where(key => !string.IsNullOrWhiteSpace(key))
            .Any(key => CryptographicOperations.FixedTimeEquals(Hash(key), provided));

        return isValid
            ? await next(context)
            : TypedResults.Problem($"A valid {HeaderName} header is required", statusCode: StatusCodes.Status401Unauthorized);
    }

    private static byte[] Hash(string value) => SHA256.HashData(Encoding.UTF8.GetBytes(value));
}
