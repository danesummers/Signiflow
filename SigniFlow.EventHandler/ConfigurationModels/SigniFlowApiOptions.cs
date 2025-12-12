namespace SigniFlow.EventHandler.ConfigurationModels;

/// <summary>
/// Configuration options for SigniFlow API integration.
/// </summary>
public class SigniFlowApiOptions
{
    /// <summary>
    /// The base URL of the SigniFlow API (e.g., "https://server.signiflow.com").
    /// </summary>
    public required string BaseUrl { get; set; }

    /// <summary>
    /// API token or username for SigniFlow authentication.
    /// </summary>
    public required string Username { get; set; }

    /// <summary>
    /// API password for SigniFlow authentication.
    /// </summary>
    public required string Password { get; set; }

    /// <summary>
    /// Optional: Timeout in seconds for API requests.
    /// </summary>
    public int TimeoutSeconds { get; set; } = 30;

    public SigniFlowApiOptions()
    {
        BaseUrl = string.Empty;
        Username = string.Empty;
        Password = string.Empty;
    }

    public SigniFlowApiOptions(string baseUrl, string username, string password, int timeoutSeconds = 30)
    {
        BaseUrl = baseUrl;
        Username = username;
        Password = password;
        TimeoutSeconds = timeoutSeconds;
    }
}
