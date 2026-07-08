using Elastic.Clients.Elasticsearch.Security;
using RolesAndMappings;

var mode = "normal"; // normal = skip roles/mappings that already exist; overwrite = always PUT
var env = "DEV";
string? hostsPathArg = null;

for (var i = 0; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--mode":
            mode = args[++i].ToLowerInvariant();
            break;
        case "--env":
            env = args[++i].ToUpperInvariant();
            break;
        case "--hosts-file":
            hostsPathArg = args[++i];
            break;
        case "--help":
        case "-h":
            PrintUsage();
            return 0;
        default:
            Console.Error.WriteLine($"Unknown argument: {args[i]}");
            PrintUsage();
            return 1;
    }
}

if (mode is not ("normal" or "overwrite"))
{
    Console.Error.WriteLine($"Invalid --mode '{mode}'. Expected 'normal' or 'overwrite'.");
    return 1;
}

var hostsPath = HostsFile.Find(hostsPathArg);
var config = HostsFile.LoadSection(hostsPath, env);

var esUrl = config["ES_HOST"];
var apiKey = config["ES_API_KEY"];
var verifySsl = !(config.TryGetValue("VERIFY_SSL", out var vs) && vs.Equals("false", StringComparison.OrdinalIgnoreCase));

var es = new EsClient(esUrl, apiKey, verifySsl);

if (!await es.PingAsync())
{
    Console.Error.WriteLine($"ES not available: {esUrl}");
    return 1;
}

Console.WriteLine($"Connected: {esUrl} (env={env}, mode={mode})\n");

// --- Roles ---
var rolesToApply = RoleCatalog.Data;
if (mode == "normal")
{
    var existing = await es.GetExistingRoleNamesAsync();
    rolesToApply = RoleCatalog.Data
        .Where(kv => !existing.Contains(kv.Key))
        .ToDictionary(kv => kv.Key, kv => kv.Value);

    foreach (var skipped in RoleCatalog.Data.Keys.Except(rolesToApply.Keys))
        Console.WriteLine($"Skipping existing role: {skipped}");
}

if (rolesToApply.Count > 0)
{
    Console.WriteLine("Creating roles...");
    foreach (var (name, def) in rolesToApply)
    {
        try
        {
            await es.PutRoleAsync(RoleBuilder.BuildRole(name, def));
            Console.WriteLine($"Role created: {name}");
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"Failed to create role {name}: {ex.Message}");
        }
    }
}
else
{
    Console.WriteLine("No new roles to create.");
}

// --- Role mappings ---
Console.WriteLine("\nStarting role mappings creation...");
var mappingNames = RoleCatalog.Data.Keys.AsEnumerable();
if (mode == "normal")
{
    var existingMappings = await es.GetExistingRoleMappingNamesAsync();
    mappingNames = mappingNames.Where(n => !existingMappings.Contains(n)).ToList();

    foreach (var skipped in RoleCatalog.Data.Keys.Except(mappingNames))
        Console.WriteLine($"Skipping existing mapping: {skipped}");
}

foreach (var name in mappingNames)
{
    try
    {
        await es.PutRoleMappingAsync(RoleBuilder.BuildRoleMapping(name));
        Console.WriteLine($"Mapping created: {name}");
    }
    catch (Exception ex)
    {
        Console.Error.WriteLine($"Failed to create mapping for {name}: {ex.Message}");
    }
}

return 0;

static void PrintUsage()
{
    Console.WriteLine("""
        Usage: dotnet run -- [--mode normal|overwrite] [--env DEV|TEST|ACC|PRD] [--hosts-file <path>]

          --mode normal     (default) skip roles/mappings that already exist on the cluster
          --mode overwrite  always create/update roles and mappings, even if they exist
          --env DEV         section of the .hosts file to read (default: DEV)
          --hosts-file      explicit path to .hosts (default: searched upward from cwd)
        """);
}
