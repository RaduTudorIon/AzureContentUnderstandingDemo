using Azure;
using Azure.AI.ContentUnderstanding;
using AzureContentUnderstandingDemo.Models;

namespace AzureContentUnderstandingDemo.Services;

public class AzureReceiptProcessingService : IReceiptProcessingService
{
    private readonly ContentUnderstandingClient _client;
    private readonly IBlobStorageService _blobStorageService;
    private readonly ILogger<AzureReceiptProcessingService> _logger;
    private readonly string _analyzerId;

    public AzureReceiptProcessingService(
        IConfiguration configuration,
        ILogger<AzureReceiptProcessingService> logger,
        IBlobStorageService blobStorageService)
    {
        var endpoint = configuration["AzureContentUnderstanding:Endpoint"]
            ?? throw new InvalidOperationException("Endpoint not configured");
        var apiKey = configuration["AzureContentUnderstanding:ApiKey"]
            ?? throw new InvalidOperationException("API key not configured");
        _analyzerId = configuration["AzureContentUnderstanding:AnalyzerId"]
            ?? throw new InvalidOperationException("AnalyzerId not configured");

        _client = new ContentUnderstandingClient(new Uri(endpoint), new AzureKeyCredential(apiKey));
        _blobStorageService = blobStorageService;
        _logger = logger;

        _logger.LogInformation("ContentUnderstandingClient initialized. Analyzer: {Id}", _analyzerId);
    }

    public async Task<RomanianReceiptResponse> ProcessReceiptAsync(Stream imageStream, string contentType)
    {
        string? blobName = null;
        try
        {
            var extension = contentType switch
            {
                "application/pdf" => ".pdf",
                "image/png"       => ".png",
                _                 => ".jpg"
            };
            var fileName = $"receipt_{DateTime.UtcNow:yyyyMMddHHmmss}{extension}";

            _logger.LogInformation("Uploading to blob storage...");
            var (sasUrl, name) = await _blobStorageService.UploadFileAndGetNameAsync(imageStream, fileName, contentType);
            blobName = name;

            _logger.LogInformation("Analyzing via Content Understanding...");
            return await ProcessReceiptFromUrlAsync(sasUrl);
        }
        finally
        {
            if (!string.IsNullOrEmpty(blobName))
            {
                try { await _blobStorageService.DeleteFileAsync(blobName); }
                catch (Exception ex) { _logger.LogWarning(ex, "Failed to delete blob {Name}", blobName); }
            }
        }
    }

    public async Task<RomanianReceiptResponse> ProcessReceiptFromUrlAsync(string imageUrl)
    {
        _logger.LogInformation("Starting analysis. Analyzer: {Id}", _analyzerId);

        // AnalyzeAsync(WaitUntil, analyzerId, IEnumerable<AnalyzeInput>)
        // AnalyzeInput.Url is the source for URL-based analysis.
        var inputs = new[] { new AnalyzeInput { Url = new Uri(imageUrl) } };

        var operation = await _client.AnalyzeAsync(WaitUntil.Completed, _analyzerId, inputs);
        var result = operation.Value;

        _logger.LogInformation("Analysis succeeded. Contents: {Count}", result.Contents.Count);

        return ParseResult(result);
    }

    private RomanianReceiptResponse ParseResult(AnalyzeResult result)
    {
        var response = new RomanianReceiptResponse();

        if (result.Contents.Count == 0)
        {
            _logger.LogWarning("No contents returned");
            return response;
        }

        var content = result.Contents[0];

        if (!string.IsNullOrEmpty(content.Markdown))
            response.AdditionalFields["Markdown"] = content.Markdown;

        var fields = content.Fields;

        if (fields == null || fields.Count == 0)
        {
            _logger.LogWarning("No fields in result");
            return response;
        }

        _logger.LogInformation("Parsing {Count} fields", fields.Count);
        foreach (var key in fields.Keys)
            _logger.LogDebug("  Field: {Key} ({FieldType})", key, fields[key].GetType().Name);

        response.MerchantName = GetString(fields, "MerchantName") ?? GetString(fields, "VendorName");
        response.TaxId        = GetString(fields, "MerchantCif")  ?? GetString(fields, "VendorTaxId");

        var dateStr = GetString(fields, "TransactionDate") ?? GetString(fields, "InvoiceDate");
        if (!string.IsNullOrEmpty(dateStr) && DateTime.TryParse(dateStr, out var date))
            response.TransactionDate = date;

        response.TaxAmount = GetDecimal(fields, "TvaTotal")     ?? GetDecimal(fields, "TotalTax");
        response.Total     = GetDecimal(fields, "GrandTotal")   ?? GetDecimal(fields, "InvoiceTotal")
                                                                ?? GetDecimal(fields, "AmountDue");

        // Line items — stored as ArrayField of ObjectFields
        var itemsField = fields.GetFieldOrDefault("LineItems") ?? fields.GetFieldOrDefault("Items");
        if (itemsField is ArrayField arrayField)
        {
            foreach (var item in arrayField.ValueArray)
            {
                if (item is not ObjectField objField) continue;
                var f = objField.ValueObject;
                response.Items.Add(new ReceiptItem
                {
                    Description = GetString(f, "Description") ?? GetString(f, "ProductCode"),
                    Quantity    = GetDecimal(f, "Quantity"),
                    Price       = GetDecimal(f, "UnitPrice"),
                    TotalPrice  = GetDecimal(f, "TotalPrice") ?? GetDecimal(f, "Amount")
                });
            }
        }

        // Copy remaining fields for visibility
        foreach (var (key, field) in fields)
            if (!IsStandardField(key))
                response.AdditionalFields[key] = GetString(fields, key) ?? field.GetType().Name;

        return response;
    }

    private static string? GetString(IDictionary<string, ContentField> fields, string name)
    {
        var f = fields.GetFieldOrDefault(name);
        return f switch
        {
            StringField sf  => sf.ValueString,
            DateField df    => df.ValueDate.ToString(),
            TimeField tf    => tf.ValueTime.ToString(),
            NumberField nf  => nf.ValueNumber?.ToString() ?? string.Empty,
            IntegerField inf => inf.ValueInteger.ToString(),
            BooleanField bf => bf.ValueBoolean.ToString(),
            _               => null
        };
    }

    private static decimal? GetDecimal(IDictionary<string, ContentField> fields, string name)
    {
        var f = fields.GetFieldOrDefault(name);
        return f switch
        {
            NumberField nf   => nf.ValueNumber.HasValue ? (decimal)nf.ValueNumber.Value : null,
            IntegerField inf => (decimal)inf.ValueInteger,
            StringField sf   => ParseDecimalString(sf.ValueString),
            _                => null
        };
    }

    private static decimal? ParseDecimalString(string? s)
    {
        if (string.IsNullOrWhiteSpace(s)) return null;
        s = s.Replace("RON", "").Replace("Lei", "").Replace("$", "")
             .Replace(",", ".").Trim();
        return decimal.TryParse(s, System.Globalization.NumberStyles.Any,
            System.Globalization.CultureInfo.InvariantCulture, out var v) ? v : null;
    }

    private static bool IsStandardField(string n) =>
        new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "MerchantName","VendorName","MerchantCif","VendorTaxId",
            "TransactionDate","InvoiceDate","LineItems","Items",
            "TvaTotal","TotalTax","GrandTotal","InvoiceTotal","AmountDue"
        }.Contains(n);
}
