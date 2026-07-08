using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Security;
using Elastic.Transport;

namespace RolesAndMappings;

public sealed class EsClient
{
    private readonly ElasticsearchClient _client;

    public EsClient(string baseUrl, string apiKey, bool verifySsl)
    {
        var settings = new ElasticsearchClientSettings(new Uri(baseUrl))
            .Authentication(new Base64ApiKey(apiKey))
            .RequestTimeout(TimeSpan.FromSeconds(60));

        if (!verifySsl)
            settings = settings.ServerCertificateValidationCallback((_, _, _, _) => true);

        _client = new ElasticsearchClient(settings);
    }

    public async Task<bool> PingAsync()
    {
        // GET / requires the "monitor" cluster privilege, which this API key may not have.
        // GetRole only needs manage_security, which is what this tool actually uses.
        var resp = await _client.Security.GetRoleAsync();
        return resp.IsValidResponse;
    }

    public async Task<HashSet<string>> GetExistingRoleNamesAsync()
    {
        var resp = await _client.Security.GetRoleAsync();
        return resp.IsValidResponse ? resp.Roles.Keys.ToHashSet() : new HashSet<string>();
    }

    public async Task<HashSet<string>> GetExistingRoleMappingNamesAsync()
    {
        var resp = await _client.Security.GetRoleMappingAsync();
        return resp.IsValidResponse ? resp.RoleMappings.Keys.ToHashSet() : new HashSet<string>();
    }

    public async Task PutRoleAsync(PutRoleRequest role)
    {
        var resp = await _client.Security.PutRoleAsync(role);
        if (!resp.IsValidResponse)
            throw new InvalidOperationException($"put_role failed: {resp.DebugInformation}");
    }

    public async Task PutRoleMappingAsync(PutRoleMappingRequest mapping)
    {
        var resp = await _client.Security.PutRoleMappingAsync(mapping);
        if (!resp.IsValidResponse)
            throw new InvalidOperationException($"put_role_mapping failed: {resp.DebugInformation}");
    }
}
