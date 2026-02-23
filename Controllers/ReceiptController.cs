using Microsoft.AspNetCore.Mvc;
using AzureContentUnderstandingDemo.Services;
using AzureContentUnderstandingDemo.Models;

namespace AzureContentUnderstandingDemo.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ReceiptController : ControllerBase
{
    private readonly IReceiptProcessingService _receiptProcessingService;
    private readonly ILogger<ReceiptController> _logger;

    public ReceiptController(
        IReceiptProcessingService receiptProcessingService,
        ILogger<ReceiptController> logger)
    {
        _receiptProcessingService = receiptProcessingService;
        _logger = logger;
    }

    /// <summary>
    /// Upload a Romanian shop receipt photo and get formatted receipt data
    /// </summary>
    /// <param name="file">Receipt image file (jpg, jpeg, png, pdf)</param>
    /// <returns>Formatted Romanian tax receipt data</returns>
    [HttpPost("upload")]
    [ProducesResponseType(typeof(RomanianReceiptResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status500InternalServerError)]
    public async Task<ActionResult<RomanianReceiptResponse>> UploadReceipt(IFormFile file)
    {
        try
        {
            // Validate file
            if (file == null || file.Length == 0)
            {
                return BadRequest(new { error = "No file uploaded" });
            }

            // Validate file type
            var allowedContentTypes = new[] { "image/jpeg", "image/jpg", "image/png", "application/pdf" };
            if (!allowedContentTypes.Contains(file.ContentType.ToLower()))
            {
                return BadRequest(new { error = "Invalid file type. Only JPEG, PNG, and PDF files are allowed." });
            }

            // Validate file size (max 20MB)
            const long maxFileSize = 20 * 1024 * 1024;
            if (file.Length > maxFileSize)
            {
                return BadRequest(new { error = "File size exceeds 20MB limit." });
            }

            _logger.LogInformation("Processing receipt upload: {FileName}, Size: {FileSize} bytes, ContentType: {ContentType}", 
                file.FileName, file.Length, file.ContentType);

            // Process the receipt
            using var stream = file.OpenReadStream();
            var result = await _receiptProcessingService.ProcessReceiptAsync(stream, file.ContentType);

            _logger.LogInformation("Receipt processed successfully: {FileName}", file.FileName);
            
            return Ok(result);
        }
        catch (InvalidOperationException ex)
        {
            _logger.LogError(ex, "Configuration error");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { error = "Service configuration error. Please check Azure Content Understanding settings." });
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Error processing receipt upload");
            return StatusCode(StatusCodes.Status500InternalServerError, 
                new { error = "An error occurred while processing the receipt." });
        }
    }

    /// <summary>
    /// Health check endpoint for the receipt processing service
    /// </summary>
    [HttpGet("health")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    public IActionResult HealthCheck()
    {
        return Ok(new { status = "healthy", service = "Receipt Processing API" });
    }
}
