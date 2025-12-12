namespace SigniFlow.EventHandler.Services;

/// <summary>
/// Service for interacting with the SigniFlow API to download documents.
/// </summary>
public interface ISigniFlowApiService
{
    /// <summary>
    /// Downloads a signed document from SigniFlow.
    /// </summary>
    /// <param name="documentId">The SigniFlow document ID.</param>
    /// <returns>The document content as a byte array and the file name.</returns>
    Task<(byte[] Content, string FileName)> DownloadDocumentAsync(string documentId);

    /// <summary>
    /// Authenticates with SigniFlow and retrieves an access token.
    /// </summary>
    /// <returns>The authentication token.</returns>
    Task<string> AuthenticateAsync();
}
