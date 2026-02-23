using System.Diagnostics;
using AzureContentUnderstandingDemo.Services;
using Scalar.AspNetCore;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddControllers();

// Add HttpClient factory (used by BlobStorageService indirectly via Azure SDK)
builder.Services.AddHttpClient();

// Add OpenAPI and Scalar (modern Swagger UI)
builder.Services.AddOpenApi();

// Register Blob Storage Service
builder.Services.AddScoped<IBlobStorageService, BlobStorageService>();

// Register Model Deployment Setup Service (one-time setup, runs on startup)
builder.Services.AddScoped<IModelDeploymentSetupService, ModelDeploymentSetupService>();

// Register Receipt Processing Service (uses ContentUnderstandingClient SDK)
builder.Services.AddScoped<IReceiptProcessingService, AzureReceiptProcessingService>();

var app = builder.Build();

// Run model deployment setup once on startup (maps deployed models to prebuilt analyzers)
// This is required before using prebuilt-receipt and other prebuilt analyzers.
// See: https://github.com/Azure-Samples/azure-ai-content-understanding-dotnet/tree/main/ModelDeploymentSetup
using (var scope = app.Services.CreateScope())
{
    var setupService = scope.ServiceProvider.GetRequiredService<IModelDeploymentSetupService>();
    var logger = scope.ServiceProvider.GetRequiredService<ILogger<Program>>();
    try
    {
        await setupService.ConfigureAsync();
    }
    catch (Exception ex)
    {
        logger.LogWarning(ex, "Model deployment setup failed — continuing anyway");
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
    app.MapScalarApiReference(); // Add Scalar UI at /scalar/v1
}

app.UseHttpsRedirection();

app.UseAuthorization();

app.MapControllers();

// Start the app and open the browser to Scalar UI when in Development
await app.StartAsync();

if (app.Environment.IsDevelopment())
{
    try
    {
        var url = app.Urls.FirstOrDefault() ?? "https://localhost:7263";
        var scalarUrl = url.TrimEnd('/') + "/scalar/v1";

        var psi = new ProcessStartInfo
        {
            FileName = scalarUrl,
            UseShellExecute = true
        };
        Process.Start(psi);

        Console.WriteLine($" Scalar API Documentation: {scalarUrl}");
        Console.WriteLine($" Receipt Upload Endpoint: {url}/api/receipt/upload\n");
    }
    catch
    {
        // ignore failures to open browser
    }
}

await app.WaitForShutdownAsync();
