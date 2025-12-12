using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using SigniFlow.EventHandler.ConfigurationModels;

namespace SigniFlow.EventHandler.Services;

/// <summary>
/// Implementation of DocuWare API integration for document upload.
/// </summary>
public class DocuWareService : IDocuWareService
{
    private readonly HttpClient _httpClient;
    private readonly DocuWareOptions _options;
    private string? _authToken;

    public DocuWareService(HttpClient httpClient, DocuWareOptions options)
    {
        _httpClient = httpClient;
        _options = options;
        _httpClient.BaseAddress = new Uri(_options.BaseUrl);
    }

    /// <inheritdoc />
    public async Task<string> AuthenticateAsync()
    {
        if (_authToken != null)
            return _authToken;

        var authData = new
        {
            Username = _options.Username,
            Password = _options.Password,
            Organization = _options.OrganizationId
        };

        var content = new StringContent(
            JsonSerializer.Serialize(authData),
            Encoding.UTF8,
            "application/json"
        );

        var response = await _httpClient.PostAsync("/DocuWare/Platform/Account/Logon", content);
        response.EnsureSuccessStatusCode();

        var responseContent = await response.Content.ReadAsStringAsync();
        var authResponse = JsonSerializer.Deserialize<AuthResponse>(responseContent);

        if (authResponse?.Token == null)
            throw new InvalidOperationException("Failed to authenticate with DocuWare: No token received");

        _authToken = authResponse.Token;
        return _authToken;
    }

    /// <inheritdoc />
    public async Task<string> UploadDocumentAsync(byte[] documentContent, string fileName, string documentId,
                                                   Dictionary<string, string>? indexFields = null)
    {
        var token = await AuthenticateAsync();

        // Create multipart form content
        using var multipartContent = new MultipartFormDataContent();

        // Add the document file
        var fileContent = new ByteArrayContent(documentContent);
        fileContent.Headers.ContentType = MediaTypeHeaderValue.Parse("application/pdf");
        multipartContent.Add(fileContent, "file", fileName);

        // Build index fields
        var fields = new Dictionary<string, string>
        {
            { "SIGNIFLOW_DOCUMENT_ID", documentId }
        };

        // Add configured index fields
        if (_options.IndexFields != null)
        {
            foreach (var field in _options.IndexFields)
            {
                fields[field.Key] = field.Value;
            }
        }

        // Add custom index fields
        if (indexFields != null)
        {
            foreach (var field in indexFields)
            {
                fields[field.Key] = field.Value;
            }
        }

        // Add document type if configured
        if (!string.IsNullOrEmpty(_options.DocumentType))
        {
            fields["DOCUMENT_TYPE"] = _options.DocumentType;
        }

        // Add fields as JSON in the request
        var fieldsJson = JsonSerializer.Serialize(new { Field = fields.Select(kvp => new {
            FieldName = kvp.Key,
            Item = kvp.Value
        }).ToList() });

        multipartContent.Add(new StringContent(fieldsJson, Encoding.UTF8, "application/json"), "fields");

        // Send request with authentication
        _httpClient.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);

        var uploadUrl = $"/DocuWare/Platform/FileCabinets/{_options.FileCabinetId}/Documents";
        var response = await _httpClient.PostAsync(uploadUrl, multipartContent);

        if (!response.IsSuccessStatusCode)
        {
            var errorContent = await response.Content.ReadAsStringAsync();
            throw new HttpRequestException(
                $"Failed to upload document to DocuWare. Status: {response.StatusCode}, Error: {errorContent}");
        }

        var responseContent = await response.Content.ReadAsStringAsync();
        var uploadResponse = JsonSerializer.Deserialize<UploadResponse>(responseContent);

        if (uploadResponse?.Id == null)
            throw new InvalidOperationException("Failed to upload document: No document ID received");

        return uploadResponse.Id;
    }

    private class AuthResponse
    {
        public string? Token { get; set; }
    }

    private class UploadResponse
    {
        public string? Id { get; set; }
    }
}
