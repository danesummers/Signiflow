namespace SigniFlow.EventHandler.ConfigurationModels;

/// <summary>
/// Configuration options for DocuWare API integration.
/// </summary>
public class DocuWareOptions
{
    /// <summary>
    /// The base URL of the DocuWare instance (e.g., "https://yourcompany.docuware.cloud").
    /// </summary>
    public required string BaseUrl { get; set; }

    /// <summary>
    /// The organization ID in DocuWare.
    /// </summary>
    public required string OrganizationId { get; set; }

    /// <summary>
    /// The file cabinet ID where documents should be uploaded.
    /// </summary>
    public required string FileCabinetId { get; set; }

    /// <summary>
    /// Username for DocuWare authentication.
    /// </summary>
    public required string Username { get; set; }

    /// <summary>
    /// Password for DocuWare authentication.
    /// </summary>
    public required string Password { get; set; }

    /// <summary>
    /// Optional: Specific document type to assign to uploaded documents.
    /// </summary>
    public string? DocumentType { get; set; }

    /// <summary>
    /// Optional: Additional index fields to set on uploaded documents.
    /// Key-value pairs for DocuWare index fields.
    /// </summary>
    public Dictionary<string, string>? IndexFields { get; set; }

    public DocuWareOptions()
    {
        BaseUrl = string.Empty;
        OrganizationId = string.Empty;
        FileCabinetId = string.Empty;
        Username = string.Empty;
        Password = string.Empty;
    }

    public DocuWareOptions(string baseUrl, string organizationId, string fileCabinetId,
                          string username, string password,
                          string? documentType = null,
                          Dictionary<string, string>? indexFields = null)
    {
        BaseUrl = baseUrl;
        OrganizationId = organizationId;
        FileCabinetId = fileCabinetId;
        Username = username;
        Password = password;
        DocumentType = documentType;
        IndexFields = indexFields;
    }
}
