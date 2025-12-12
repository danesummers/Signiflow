using System.Diagnostics.CodeAnalysis;
using Microsoft.Extensions.Logging;
using Moq;
using SigniFlow.EventHandler.Handlers;
using SigniFlow.EventHandler.HttpModels;
using SigniFlow.EventHandler.Services;

namespace SigniFlow.EventHandler.Tests;

[TestFixture(Description = "Tests for DocuWareEventHandler")]
[ExcludeFromCodeCoverage]
public class DocuWareEventHandlerTests
{
    private Mock<ISigniFlowApiService> _signiFlowApiService;
    private Mock<IDocuWareService> _docuWareService;
    private Mock<ILogger<DocuWareEventHandler>> _logger;
    private DocuWareEventHandler _handler;

    [SetUp]
    public void Setup()
    {
        _signiFlowApiService = new Mock<ISigniFlowApiService>();
        _docuWareService = new Mock<IDocuWareService>();
        _logger = new Mock<ILogger<DocuWareEventHandler>>();

        _handler = new DocuWareEventHandler(
            _signiFlowApiService.Object,
            _docuWareService.Object,
            _logger.Object);
    }

    [Test(Description = "HandleDocumentSigned should successfully upload document to DocuWare")]
    public async Task HandleDocumentSigned_UploadsDocumentToDocuWare_OnSuccess()
    {
        // Arrange
        var documentId = "test-doc-123";
        var fileName = "test-document.pdf";
        var documentContent = new byte[] { 1, 2, 3, 4, 5 };
        var docuWareDocId = "docuware-123";

        var signiFlowEvent = new SigniFlowEvent(
            sfs: "testSecret",
            et: "Document Signed",
            di: documentId,
            ui: "user-123",
            ue: "test@example.com",
            ed: DateTime.UtcNow,
            fi: "form-123",
            fn: "Test Form",
            adf: "custom-data"
        );

        _handler.SigniflowEvent = signiFlowEvent;

        _signiFlowApiService
            .Setup(x => x.DownloadDocumentAsync(documentId))
            .ReturnsAsync((documentContent, fileName));

        _docuWareService
            .Setup(x => x.UploadDocumentAsync(
                It.IsAny<byte[]>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()))
            .ReturnsAsync(docuWareDocId);

        // Act
        var result = await _handler.HandleDocumentSigned();

        // Assert
        Assert.That(result.Success, Is.True);
        Assert.That(result.Message, Does.Contain(docuWareDocId));

        _signiFlowApiService.Verify(
            x => x.DownloadDocumentAsync(documentId),
            Times.Once);

        _docuWareService.Verify(
            x => x.UploadDocumentAsync(
                documentContent,
                fileName,
                documentId,
                It.Is<Dictionary<string, string>>(d =>
                    d.ContainsKey("EVENT_TYPE") &&
                    d.ContainsKey("SIGNER_USER_ID") &&
                    d.ContainsKey("SIGNER_EMAIL") &&
                    d.ContainsKey("FORM_ID") &&
                    d.ContainsKey("FORM_NAME"))),
            Times.Once);
    }

    [Test(Description = "HandleDocumentCompleted should successfully upload document to DocuWare")]
    public async Task HandleDocumentCompleted_UploadsDocumentToDocuWare_OnSuccess()
    {
        // Arrange
        var documentId = "test-doc-456";
        var fileName = "completed-document.pdf";
        var documentContent = new byte[] { 5, 4, 3, 2, 1 };
        var docuWareDocId = "docuware-456";

        var signiFlowEvent = new SigniFlowEvent(
            sfs: "testSecret",
            et: "Document Completed",
            di: documentId,
            ui: "user-456",
            ue: "completed@example.com",
            ed: DateTime.UtcNow,
            fi: null,
            fn: null,
            adf: null
        );

        _handler.SigniflowEvent = signiFlowEvent;

        _signiFlowApiService
            .Setup(x => x.DownloadDocumentAsync(documentId))
            .ReturnsAsync((documentContent, fileName));

        _docuWareService
            .Setup(x => x.UploadDocumentAsync(
                It.IsAny<byte[]>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()))
            .ReturnsAsync(docuWareDocId);

        // Act
        var result = await _handler.HandleDocumentCompleted();

        // Assert
        Assert.That(result.Success, Is.True);
        Assert.That(result.Message, Does.Contain(docuWareDocId));

        _signiFlowApiService.Verify(
            x => x.DownloadDocumentAsync(documentId),
            Times.Once);

        _docuWareService.Verify(
            x => x.UploadDocumentAsync(
                documentContent,
                fileName,
                documentId,
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Test(Description = "HandleDocumentSigned should return failure when document ID is missing")]
    public async Task HandleDocumentSigned_ReturnsFailure_WhenDocumentIdMissing()
    {
        // Arrange
        var signiFlowEvent = new SigniFlowEvent(
            sfs: "testSecret",
            et: "Document Signed",
            di: "",
            ui: "user-123",
            ue: "test@example.com",
            ed: DateTime.UtcNow,
            fi: null,
            fn: null,
            adf: null
        );

        _handler.SigniflowEvent = signiFlowEvent;

        // Act
        var result = await _handler.HandleDocumentSigned();

        // Assert
        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Does.Contain("No Document ID"));

        _signiFlowApiService.Verify(
            x => x.DownloadDocumentAsync(It.IsAny<string>()),
            Times.Never);

        _docuWareService.Verify(
            x => x.UploadDocumentAsync(
                It.IsAny<byte[]>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Never);
    }

    [Test(Description = "HandleDocumentSigned should return failure when downloaded document is empty")]
    public async Task HandleDocumentSigned_ReturnsFailure_WhenDocumentIsEmpty()
    {
        // Arrange
        var documentId = "test-doc-789";
        var fileName = "empty-document.pdf";
        var emptyContent = Array.Empty<byte>();

        var signiFlowEvent = new SigniFlowEvent(
            sfs: "testSecret",
            et: "Document Signed",
            di: documentId,
            ui: "user-123",
            ue: "test@example.com",
            ed: DateTime.UtcNow,
            fi: null,
            fn: null,
            adf: null
        );

        _handler.SigniflowEvent = signiFlowEvent;

        _signiFlowApiService
            .Setup(x => x.DownloadDocumentAsync(documentId))
            .ReturnsAsync((emptyContent, fileName));

        // Act
        var result = await _handler.HandleDocumentSigned();

        // Assert
        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Does.Contain("Downloaded document is empty"));

        _signiFlowApiService.Verify(
            x => x.DownloadDocumentAsync(documentId),
            Times.Once);

        _docuWareService.Verify(
            x => x.UploadDocumentAsync(
                It.IsAny<byte[]>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Never);
    }

    [Test(Description = "HandleDocumentSigned should return failure when SigniFlow API throws exception")]
    public async Task HandleDocumentSigned_ReturnsFailure_WhenSigniFlowApiThrowsException()
    {
        // Arrange
        var documentId = "test-doc-error";

        var signiFlowEvent = new SigniFlowEvent(
            sfs: "testSecret",
            et: "Document Signed",
            di: documentId,
            ui: "user-123",
            ue: "test@example.com",
            ed: DateTime.UtcNow,
            fi: null,
            fn: null,
            adf: null
        );

        _handler.SigniflowEvent = signiFlowEvent;

        _signiFlowApiService
            .Setup(x => x.DownloadDocumentAsync(documentId))
            .ThrowsAsync(new HttpRequestException("Network error"));

        // Act
        var result = await _handler.HandleDocumentSigned();

        // Assert
        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Does.Contain("HTTPError"));

        _signiFlowApiService.Verify(
            x => x.DownloadDocumentAsync(documentId),
            Times.Once);

        _docuWareService.Verify(
            x => x.UploadDocumentAsync(
                It.IsAny<byte[]>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Never);
    }

    [Test(Description = "HandleDocumentSigned should return failure when DocuWare upload fails")]
    public async Task HandleDocumentSigned_ReturnsFailure_WhenDocuWareUploadFails()
    {
        // Arrange
        var documentId = "test-doc-upload-fail";
        var fileName = "test-document.pdf";
        var documentContent = new byte[] { 1, 2, 3, 4, 5 };

        var signiFlowEvent = new SigniFlowEvent(
            sfs: "testSecret",
            et: "Document Signed",
            di: documentId,
            ui: "user-123",
            ue: "test@example.com",
            ed: DateTime.UtcNow,
            fi: null,
            fn: null,
            adf: null
        );

        _handler.SigniflowEvent = signiFlowEvent;

        _signiFlowApiService
            .Setup(x => x.DownloadDocumentAsync(documentId))
            .ReturnsAsync((documentContent, fileName));

        _docuWareService
            .Setup(x => x.UploadDocumentAsync(
                It.IsAny<byte[]>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()))
            .ThrowsAsync(new InvalidOperationException("DocuWare upload failed"));

        // Act
        var result = await _handler.HandleDocumentSigned();

        // Assert
        Assert.That(result.Success, Is.False);
        Assert.That(result.Message, Does.Contain("Error"));

        _signiFlowApiService.Verify(
            x => x.DownloadDocumentAsync(documentId),
            Times.Once);

        _docuWareService.Verify(
            x => x.UploadDocumentAsync(
                It.IsAny<byte[]>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()),
            Times.Once);
    }

    [Test(Description = "HandleDocumentSigned should include all available event data in index fields")]
    public async Task HandleDocumentSigned_IncludesAllEventData_InIndexFields()
    {
        // Arrange
        var documentId = "test-doc-full-data";
        var fileName = "full-data.pdf";
        var documentContent = new byte[] { 1, 2, 3 };
        var docuWareDocId = "docuware-full";
        var eventDate = DateTime.UtcNow;

        var signiFlowEvent = new SigniFlowEvent(
            sfs: "testSecret",
            et: "Document Signed",
            di: documentId,
            ui: "user-789",
            ue: "fulldata@example.com",
            ed: eventDate,
            fi: "form-789",
            fn: "Full Data Form",
            adf: "additional-custom-data"
        );

        _handler.SigniflowEvent = signiFlowEvent;

        _signiFlowApiService
            .Setup(x => x.DownloadDocumentAsync(documentId))
            .ReturnsAsync((documentContent, fileName));

        _docuWareService
            .Setup(x => x.UploadDocumentAsync(
                It.IsAny<byte[]>(),
                It.IsAny<string>(),
                It.IsAny<string>(),
                It.IsAny<Dictionary<string, string>>()))
            .ReturnsAsync(docuWareDocId);

        // Act
        var result = await _handler.HandleDocumentSigned();

        // Assert
        Assert.That(result.Success, Is.True);

        _docuWareService.Verify(
            x => x.UploadDocumentAsync(
                documentContent,
                fileName,
                documentId,
                It.Is<Dictionary<string, string>>(d =>
                    d["EVENT_TYPE"] == "DocumentSigned" &&
                    d["SIGNER_USER_ID"] == "user-789" &&
                    d["SIGNER_EMAIL"] == "fulldata@example.com" &&
                    d["FORM_ID"] == "form-789" &&
                    d["FORM_NAME"] == "Full Data Form" &&
                    d["ADDITIONAL_DATA"] == "additional-custom-data" &&
                    d.ContainsKey("EVENT_DATE"))),
            Times.Once);
    }
}
