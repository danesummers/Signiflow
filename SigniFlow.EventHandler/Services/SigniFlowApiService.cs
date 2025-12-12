using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SigniFlow.EventHandler.ConfigurationModels;

namespace SigniFlow.EventHandler.Services;

/// <summary>
/// Implementation of SigniFlow API integration for downloading signed documents.
/// </summary>
public class SigniFlowApiService : ISigniFlowApiService
{
    private readonly HttpClient _httpClient;
    private readonly SigniFlowApiOptions _options;
    private string? _authToken;
    private DateTime _tokenExpiry = DateTime.MinValue;

    public SigniFlowApiService(HttpClient httpClient, SigniFlowApiOptions options)
    {
        _httpClient = httpClient;
        _options = options;
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
        _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSeconds);
    }

    /// <inheritdoc />
    public async Task<string> AuthenticateAsync()
    {
        // Return cached token if still valid
        if (_authToken != null && DateTime.UtcNow < _tokenExpiry)
            return _authToken;

        var loginRequest = new
        {
            UserName = _options.Username,
            Password = _options.Password
        };

        var content = new StringContent(
            JsonSerializer.Serialize(loginRequest),
            Encoding.UTF8,
            "application/json"
        );

        var response = await _httpClient.PostAsync("/api/login", content);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"Failed to authenticate with SigniFlow. Status: {response.StatusCode}, Error: {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<AuthResponse>(responseContent,
            new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

        if (authResponse?.Token == null)
            throw new InvalidOperationException("Failed to authenticate with SigniFlow: No token received");

        _authToken = authResponse.Token;
        // Set token expiry (SigniFlow tokens typically last 24 hours, setting to 23 hours to be safe)
        _tokenExpiry = DateTime.UtcNow.AddHours(23);

        return _authToken;
    }

    /// <inheritdoc />
    public async Task<(byte[] Content, string FileName)> DownloadDocumentAsync(string documentId)
    {
        var token = await AuthenticateAsync();

        // Set authentication header
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        // Download the document
        var downloadUrl = $"/api/documents/{documentId}/download";
        var response = await _httpClient.GetAsync(downloadUrl);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"Failed to download document from SigniFlow. DocumentID: {documentId}, Status: {response.StatusCode}, Error: {errorContent}");
        }

        // Get the content
        var documentContent = await response.Content.ReadAsByteArrayAsync();

        // Try to get filename from Content-Disposition header
        string fileName = $"document_{documentId}.pdf";
        if (response.Content.Headers.ContentDisposition?.FileName != null)
        {
            fileName = response.Content.Headers.ContentDisposition.FileName.Trim('"');
        }
        else if (response.Content.Headers.ContentDisposition?.FileNameStar != null)
        {
            fileName = response.Content.Headers.ContentDisposition.FileNameStar.Trim('"');
        }

        return (documentContent, fileName);
    }

    private class AuthResponse
    {
        public string? Token { get; set; }
        public DateTime? ExpiresAt { get; set; }
    }
}
