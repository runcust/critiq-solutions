namespace Critiq.Analytics.Matomo;

/// <summary>Thrown when Matomo answers with <c>{"result":"error"}</c> or an unexpected payload.</summary>
public sealed class MatomoApiException(string method, string message, Exception? inner = null)
    : Exception($"Matomo API {method} failed: {message}", inner)
{
    public string Method { get; } = method;
}
