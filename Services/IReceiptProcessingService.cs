using AzureContentUnderstandingDemo.Models;

namespace AzureContentUnderstandingDemo.Services;

public interface IReceiptProcessingService
{
    Task<RomanianReceiptResponse> ProcessReceiptAsync(Stream imageStream, string contentType);
    Task<RomanianReceiptResponse> ProcessReceiptFromUrlAsync(string imageUrl);
}
