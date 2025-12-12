namespace SigniFlow.EventHandler.Services;

/// <summary>
/// Service for uploading documents to DocuWare.
/// </summary>
public interface IDocuWareService
{
    /// <summary>
    /// Uploads a document to DocuWare.
    /// </summary>
    /// <param name="documentContent">The document content as a byte array.</param>
    /// <param name="fileName">The name of the file to upload.</param>
    /// <param name="documentId">The SigniFlow document ID for tracking.</param>
    /// <param name="indexFields">Optional additional index fields to set on the document.</param>
    /// <returns>The DocuWare document ID if successful.</returns>
    Task<string> UploadDocumentAsync(byte[] documentContent, string fileName, string documentId,
                                     Dictionary<string, string>? indexFields = null);

    /// <summary>
    /// Authenticates with DocuWare and retrieves an access token.
    /// </summary>
    /// <returns>The authentication token.</returns>
    Task<string> AuthenticateAsync();
}
