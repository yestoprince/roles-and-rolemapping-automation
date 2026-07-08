using Elastic.Clients.Elasticsearch;
using Elastic.Clients.Elasticsearch.Security;

namespace RolesAndMappings;

public static class RoleBuilder
{
    private static readonly string[] KibanaFeatures = { "discover", "dashboard", "visualize", "actions", "stackAlerts" };

    public static PutRoleRequest BuildRole(string name, RoleDefinition def)
    {
        var names = def.Indexes.Select(i => (IndexName)i).ToArray();
        var appPrivileges = KibanaFeatures.Select(f => $"feature_{f}.{def.Privilege}").ToArray();
        var resources = def.Spaces.Select(s => $"space:{s.Trim()}").ToArray();

        return new PutRoleRequest(name)
        {
            // No FieldSecurity: omitting it is ES's default "no field restriction",
            // which is what {"grant":["*"],"except":[]} means anyway. The SDK's Fields
            // type collapses a 1-element array to a bare string when serialized, which
            // ES's strict role parser rejects — so it can't be set explicitly here.
            Indices = new[]
            {
                new IndicesPrivileges(names, new[] { (IndexPrivilege)def.Privilege })
                {
                    AllowRestrictedIndices = false,
                },
            },
            Applications = new[]
            {
                new ApplicationPrivileges("kibana-.kibana", appPrivileges, resources),
            },
            Description = $"{string.Join(", ", def.Spaces)} ({def.Privilege})",
        };
    }

    public static PutRoleMappingRequest BuildRoleMapping(string name)
    {
        return new PutRoleMappingRequest(name)
        {
            Enabled = true,
            Roles = new[] { name },
            Rules = new RoleMappingRule
            {
                All = new[]
                {
                    new RoleMappingRule { Field = new KeyValuePair<Field, ICollection<FieldValue>>("realm.name", new FieldValue[] { "saml-azure-ad" }) },
                    new RoleMappingRule { Field = new KeyValuePair<Field, ICollection<FieldValue>>("groups", new FieldValue[] { name }) },
                },
            },
        };
    }
}
