# Azure Content Understanding — Romanian Receipt Demo

A .NET 10 API that reads Romanian shop receipts from a photo and returns the data as JSON. Built as a demo for [Azure AI Content Understanding](https://learn.microsoft.com/azure/ai-services/content-understanding/).

Point it at a receipt image, get back the store name, items, VAT, and total — no parsing rules, no templates.

```json
{
  "merchantName": "Shop Name SRL",
  "taxId": "RO12345678",
  "transactionDate": "2024-01-15T00:00:00",
  "items": [
    { "description": "Paine alba", "quantity": 2.0, "price": 5.50, "totalPrice": 11.00 }
  ],
  "taxAmount": 3.80,
  "total": 23.79
}
```

The image is uploaded to Azure Blob Storage, analyzed by a trained Content Understanding analyzer, and the result is returned as structured JSON. The blob is deleted after analysis.

## Getting started

You'll need:
- [.NET 10 SDK](https://dotnet.microsoft.com/download)
- An [Azure AI Services](https://learn.microsoft.com/azure/ai-services/content-understanding/) resource with Content Understanding enabled
- An Azure Blob Storage account
- A trained analyzer in [Azure AI Foundry](https://ai.azure.com) (this demo uses one called `romanian_tax_receipt`)

Create `appsettings.Development.json` in the project root — it's git-ignored so your keys stay local:

```json
{
  "AzureContentUnderstanding": {
    "Endpoint": "https://<your-resource>.services.ai.azure.com/",
    "ApiKey": "<your-api-key>",
    "ApiVersion": "2025-11-01",
    "AnalyzerId": "<your-analyzer-id>",
    "Gpt41Deployment": "<gpt-4.1-deployment-name>",
    "Gpt41MiniDeployment": "<gpt-4.1-mini-deployment-name>",
    "TextEmbedding3LargeDeployment": "<text-embedding-3-large-deployment-name>"
  },
  "AzureBlobStorage": {
    "ConnectionString": "<your-blob-storage-connection-string>",
    "ContainerName": "<your-container-name>"
  }
}
```

| Setting | Where to find it |
|---------|-----------------|
| `Endpoint` / `ApiKey` | Azure Portal → AI Services resource → Keys and Endpoint |
| `AnalyzerId` | Azure AI Foundry → Content Understanding → your analyzer |
| Deployment names | Azure AI Foundry → Deployments |
| `ConnectionString` | Azure Portal → Storage Account → Access keys |

```bash
dotnet run
```

Opens the Scalar API docs at `/scalar/v1` — you can test the upload endpoint right there.

## API

### `POST /api/receipt/upload`

Multipart form upload, field name `file`. Accepted: JPEG, PNG, PDF (max 20 MB).

```bash
curl -X POST https://localhost:7263/api/receipt/upload -F "file=@receipt.jpg" -k
```

Response includes: `merchantName`, `taxId`, `transactionDate`, `items` (with `description`, `quantity`, `price`, `totalPrice`), `taxAmount`, `total`, `additionalFields`.

### `GET /api/receipt/health`

Returns `{ "status": "healthy" }`.

## Project structure

```
├── Controllers/ReceiptController.cs              # upload + health endpoints
├── Models/RomanianReceiptResponse.cs             # response shape
├── Services/
│   ├── AzureReceiptProcessingService.cs          # calls Content Understanding
│   ├── BlobStorageService.cs                     # temporary blob upload/delete
│   └── ModelDeploymentSetupService.cs            # wires up model deployments on startup
└── Program.cs
```

`appsettings.json` and `appsettings.Development.json` are in `.gitignore`. Keep them there.
