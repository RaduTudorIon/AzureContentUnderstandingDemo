using Azure;
using Azure.AI.ContentUnderstanding;

namespace AzureContentUnderstandingDemo.Services;

/// <summary>
/// One-time setup that maps deployed model names to the prebuilt analyzers.
/// Equivalent of the official ModelDeploymentSetup sample:
/// https://github.com/Azure-Samples/azure-ai-content-understanding-dotnet/tree/main/ModelDeploymentSetup
/// UpdateDefaultsAsync accepts IDictionary&lt;string,string&gt; where keys are the
/// well-known model role names used by Content Understanding.
/// </summary>
public interface IModelDeploymentSetupService
{
    Task ConfigureAsync();
}

public class ModelDeploymentSetupService : IModelDeploymentSetupService
{
    private readonly ContentUnderstandingClient _client;
    private readonly ILogger<ModelDeploymentSetupService> _logger;
    private readonly Dictionary<string, string> _deploymentMap;

    public ModelDeploymentSetupService(IConfiguration configuration, ILogger<ModelDeploymentSetupService> logger)
    {
        var endpoint = configuration["AzureContentUnderstanding:Endpoint"]
            ?? throw new InvalidOperationException("Endpoint not configured");
        var apiKey = configuration["AzureContentUnderstanding:ApiKey"]
            ?? throw new InvalidOperationException("API key not configured");

        _client = new ContentUnderstandingClient(new Uri(endpoint), new AzureKeyCredential(apiKey));
        _logger = logger;

        _deploymentMap = new Dictionary<string, string>
        {
            ["gpt-4.1"]                = configuration["AzureContentUnderstanding:Gpt41Deployment"]
                                         ?? throw new InvalidOperationException("Gpt41Deployment not configured"),
            ["gpt-4.1-mini"]           = configuration["AzureContentUnderstanding:Gpt41MiniDeployment"]
                                         ?? throw new InvalidOperationException("Gpt41MiniDeployment not configured"),
            ["text-embedding-3-large"] = configuration["AzureContentUnderstanding:TextEmbedding3LargeDeployment"]
                                         ?? throw new InvalidOperationException("TextEmbedding3LargeDeployment not configured")
        };
    }

    public async Task ConfigureAsync()
    {
        _logger.LogInformation("Configuring model deployment defaults...");
        foreach (var (model, deployment) in _deploymentMap)
            _logger.LogInformation("  {Model} -> {Deployment}", model, deployment);

        // SDK method: UpdateDefaultsAsync(IDictionary<string,string>)
        // Keys are model role names, values are your deployment names.
        await _client.UpdateDefaultsAsync(_deploymentMap);

        _logger.LogInformation("Model deployment defaults configured successfully");
    }
}
