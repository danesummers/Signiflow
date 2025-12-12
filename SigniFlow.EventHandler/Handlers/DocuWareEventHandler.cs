using Microsoft.Extensions.Logging;
using SigniFlow.EventHandler.HttpModels;
using SigniFlow.EventHandler.Services;

namespace SigniFlow.EventHandler.Handlers;

/// <summary>
/// Event handler implementation that uploads signed documents from SigniFlow to DocuWare.
/// </summary>
public class DocuWareEventHandler : IEventHandler
{
    private readonly ISigniFlowApiService _signiFlowApiService;
    private readonly IDocuWareService _docuWareService;
    private readonly ILogger<DocuWareEventHandler>? _logger;

    public SigniFlowEvent SigniflowEvent { get; set; } = null!;

    public DocuWareEventHandler(
        ISigniFlowApiService signiFlowApiService,
        IDocuWareService docuWareService,
        ILogger<DocuWareEventHandler>? logger = null)
    {
        _signiFlowApiService = signiFlowApiService;
        _docuWareService = docuWareService;
        _logger = logger;
    }

    /// <summary>
    /// Handles the DocumentSigned event by downloading the signed document from SigniFlow
    /// and uploading it to DocuWare.
    /// </summary>
    public async Task<SigniFlowEventResult> HandleDocumentSigned()
    {
        return await ProcessDocumentUploadAsync("DocumentSigned");
    }

    /// <summary>
    /// Handles the DocumentCompleted event by downloading the completed document from SigniFlow
    /// and uploading it to DocuWare.
    /// </summary>
    public async Task<SigniFlowEventResult> HandleDocumentCompleted()
    {
        return await ProcessDocumentUploadAsync("DocumentCompleted");
    }

    private async Task<SigniFlowEventResult> ProcessDocumentUploadAsync(string eventType)
    {
        try
        {
            _logger?.LogInformation(
                "Processing {EventType} event for Document ID: {DocumentId}",
                eventType, SigniflowEvent.DI);

            // Validate that we have a document ID
            if (string.IsNullOrWhiteSpace(SigniflowEvent.DI))
            {
                _logger?.LogError("No Document ID provided in SigniFlow event");
                return new SigniFlowEventResult(false, "No Document ID provided");
            }

            // Download the signed document from SigniFlow
            _logger?.LogInformation("Downloading document {DocumentId} from SigniFlow", SigniflowEvent.DI);
            var (documentContent, fileName) = await _signiFlowApiService.DownloadDocumentAsync(SigniflowEvent.DI);

            if (documentContent == null || documentContent.Length == 0)
            {
                _logger?.LogError("Downloaded document is empty for Document ID: {DocumentId}", SigniflowEvent.DI);
                return new SigniFlowEventResult(false, "Downloaded document is empty");
            }

            _logger?.LogInformation(
                "Successfully downloaded document {DocumentId} ({FileSize} bytes, FileName: {FileName})",
                SigniflowEvent.DI, documentContent.Length, fileName);

            // Build additional index fields from the event
            var indexFields = new Dictionary<string, string>
            {
                { "EVENT_TYPE", eventType },
                { "EVENT_DATE", SigniflowEvent.ED.ToString("yyyy-MM-dd HH:mm:ss") }
            };

            // Add user information if available
            if (!string.IsNullOrWhiteSpace(SigniflowEvent.UI))
            {
                indexFields["SIGNER_USER_ID"] = SigniflowEvent.UI;
            }

            if (!string.IsNullOrWhiteSpace(SigniflowEvent.UE))
            {
                indexFields["SIGNER_EMAIL"] = SigniflowEvent.UE;
            }

            // Add form information if available
            if (!string.IsNullOrWhiteSpace(SigniflowEvent.FI))
            {
                indexFields["FORM_ID"] = SigniflowEvent.FI;
            }

            if (!string.IsNullOrWhiteSpace(SigniflowEvent.FN))
            {
                indexFields["FORM_NAME"] = SigniflowEvent.FN;
            }

            // Add additional data if provided
            if (!string.IsNullOrWhiteSpace(SigniflowEvent.ADF))
            {
                indexFields["ADDITIONAL_DATA"] = SigniflowEvent.ADF;
            }

            // Upload to DocuWare
            _logger?.LogInformation("Uploading document {DocumentId} to DocuWare", SigniflowEvent.DI);
            var docuWareDocId = await _docuWareService.UploadDocumentAsync(
                documentContent,
                fileName,
                SigniflowEvent.DI,
                indexFields);

            _logger?.LogInformation(
                "Successfully uploaded document {DocumentId} to DocuWare with DocuWare ID: {DocuWareId}",
                SigniflowEvent.DI, docuWareDocId);

            return new SigniFlowEventResult(true, $"DocumentUploadedToDocuWare:{docuWareDocId}");
        }
        catch (HttpRequestException ex)
        {
            _logger?.LogError(ex,
                "HTTP error processing {EventType} event for Document ID: {DocumentId}",
                eventType, SigniflowEvent.DI);
            return new SigniFlowEventResult(false, $"HTTPError:{ex.Message}");
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex,
                "Error processing {EventType} event for Document ID: {DocumentId}",
                eventType, SigniflowEvent.DI);
            return new SigniFlowEventResult(false, $"Error:{ex.Message}");
        }
    }
}
