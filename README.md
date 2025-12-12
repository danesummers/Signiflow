# Event-Handler-Library
A library for creating SigniFlow Event Handlers

[![Nuget](https://img.shields.io/nuget/v/SigniFlow.EventHandler) ![Nuget](https://img.shields.io/nuget/dt/SigniFlow.EventHandler)](https://www.nuget.org/packages/SigniFlow.EventHandler/)

To learn what an Event Handler is, please consult our [Event Handler product page](https://www.signiflow.com/connect-with-eventhandler/)

## Usage

This library supports [.NET Minimal APIs](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/minimal-apis?view=aspnetcore-8.0):

```CSharp
// Setup WebApp builder
var builder = WebApplication.CreateBuilder(args);

var myAuthOptions = new EventHandlerAuthOptions(signiFlowSecret: "myEventHandlerSecret"); /// Your secret as set up in your business config in SigniFlow
builder.Services.SetupEventHandler<MyEventHandlerImpl>(myAuthOptions); // You'll need to implement your own IEventHandler

// Build WebApp
var app = builder.Build();

// Register event handler API
app.UseEventHandler("/path/to/receiver");

// Run WebApp
app.Run();
```

## DocuWare Integration

The library includes a pre-built integration for uploading signed documents from SigniFlow to DocuWare. This handler automatically downloads signed documents from SigniFlow and uploads them to your DocuWare file cabinet with relevant metadata.

### Features

- Automatic document download from SigniFlow when documents are signed or completed
- Document upload to DocuWare with index fields
- Metadata preservation (signer information, form data, event details)
- Comprehensive error handling and logging
- Support for custom index fields

### Setup

1. Install the package:
```bash
dotnet add package SigniFlow.EventHandler
```

2. Configure the handler in your application:

```CSharp
using SigniFlow.EventHandler.ConfigurationModels;
using SigniFlow.EventHandler.Handlers;
using SigniFlow.EventHandler.Services;

var builder = WebApplication.CreateBuilder(args);

// Configure SigniFlow Event Handler authentication
var eventHandlerAuthOptions = new EventHandlerAuthOptions(
    signiFlowSecret: "your-signiflow-event-handler-secret"
);

// Configure SigniFlow API (for downloading documents)
var signiFlowApiOptions = new SigniFlowApiOptions(
    baseUrl: "https://server.signiflow.com",
    username: "your-signiflow-username",
    password: "your-signiflow-password"
);

// Configure DocuWare (for uploading documents)
var docuWareOptions = new DocuWareOptions(
    baseUrl: "https://yourcompany.docuware.cloud",
    organizationId: "your-org-id",
    fileCabinetId: "your-cabinet-id",
    username: "your-docuware-username",
    password: "your-docuware-password",
    documentType: "SignedDocument", // Optional
    indexFields: new Dictionary<string, string> // Optional
    {
        { "DEPARTMENT", "Legal" },
        { "DOCUMENT_SOURCE", "SigniFlow" }
    }
);

// Register services
builder.Services.AddSingleton(signiFlowApiOptions);
builder.Services.AddSingleton(docuWareOptions);
builder.Services.AddHttpClient<ISigniFlowApiService, SigniFlowApiService>();
builder.Services.AddHttpClient<IDocuWareService, DocuWareService>();

// Register the DocuWare event handler
builder.Services.SetupEventHandler<DocuWareEventHandler>(eventHandlerAuthOptions);

var app = builder.Build();

// Register event handler endpoint
app.UseEventHandler("/api/signiflow/webhook");

app.Run();
```

### Metadata Fields

The DocuWare integration automatically sets the following index fields on uploaded documents:

| Field Name | Description | Source |
|------------|-------------|--------|
| `SIGNIFLOW_DOCUMENT_ID` | The original SigniFlow document ID | Event.DI |
| `EVENT_TYPE` | The type of event (DocumentSigned/DocumentCompleted) | Event handler |
| `EVENT_DATE` | When the event occurred | Event.ED |
| `SIGNER_USER_ID` | SigniFlow user ID of the signer | Event.UI |
| `SIGNER_EMAIL` | Email of the signer | Event.UE |
| `FORM_ID` | Form ID if applicable | Event.FI |
| `FORM_NAME` | Form name if applicable | Event.FN |
| `ADDITIONAL_DATA` | Any additional custom data | Event.ADF |

### Supported Events

The DocuWare handler processes these SigniFlow events:

- **DocumentSigned** - Triggered when a document is signed
- **DocumentCompleted** - Triggered when all signatures are complete

### Configuration in SigniFlow

1. Log into your SigniFlow account
2. Navigate to Settings > Business Config > Event Handlers
3. Create a new Event Handler with:
   - **URL**: Your handler endpoint (e.g., `https://yourapp.com/api/signiflow/webhook`)
   - **Secret**: The same secret you configured in `EventHandlerAuthOptions`
   - **Events**: Select "Document Signed" and/or "Document Completed"

### Error Handling

The handler returns standardized responses:

- **Success**: `Suc:DocumentUploadedToDocuWare:{docuWareDocumentId}`
- **Failure**: `Err:{error-message}`

All errors are logged using `ILogger<DocuWareEventHandler>` if configured.

### Custom Implementation

You can also create your own custom event handler by implementing the `IEventHandler` interface:

```CSharp
using SigniFlow.EventHandler;
using SigniFlow.EventHandler.HttpModels;

public class MyCustomEventHandler : IEventHandler
{
    public SigniFlowEvent SigniflowEvent { get; set; }

    public async Task<SigniFlowEventResult> HandleDocumentSigned()
    {
        // Your custom logic here
        var documentId = SigniflowEvent.DI;

        // Process the signed document

        return new SigniFlowEventResult(true, "Custom processing completed");
    }

    // Override other event methods as needed
}
```

### Testing

The library includes comprehensive unit tests. To run them:

```bash
dotnet test
```