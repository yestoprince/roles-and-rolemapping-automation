# RolesAndMappings

.NET console tool that creates/updates Elasticsearch security roles and role mappings for the Bejo Kibana spaces, using the official [Elastic.Clients.Elasticsearch](https://www.elastic.co/docs/reference/elasticsearch/clients/dotnet) client.

Port of a Python script that did the same via `elasticsearch-py`.

## Setup

Copy `.hosts` to `.host` (or edit `.hosts` directly for local use) and fill in real values per environment:

```ini
[DEV]
ES_HOST=https://<deployment>.es.<region>.elastic-cloud.com
KIBANA_HOST=https://<deployment>.kb.<region>.elastic-cloud.com
ES_API_KEY=<base64 id:api_key>
VERIFY_SSL=false
```

`.hosts` / `.host` are gitignored — never commit real API keys.

## Run

```bash
dotnet run -- [--mode normal|overwrite] [--env DEV|TEST|ACC|PRD] [--hosts-file <path>]
```

- `--mode normal` (default) — skip roles/mappings that already exist on the cluster.
- `--mode overwrite` — always create/update, even if they exist.
- `--env DEV` — which `.hosts` section to read (default `DEV`).
- `--hosts-file` — explicit path to the hosts file. If omitted, searched upward from the current directory.

Example:

```bash
dotnet run -- --mode overwrite --env DEV
```

## What it does

For every role defined in `RoleCatalog.cs`:

1. Creates the Elasticsearch role — index privileges on the role's index patterns, plus Kibana feature privileges (`discover`, `dashboard`, `visualize`, `actions`, `stackAlerts`) scoped to its Kibana spaces.
2. Creates a matching role mapping — assigns the role to any SAML (`saml-azure-ad`) user whose Azure AD group matches the role name.

Roles and mappings are created **one at a time**, not in bulk — a single bad definition only fails that one role instead of aborting the whole run.

## Project layout

| File | Responsibility |
|---|---|
| [RoleCatalog.cs](RoleCatalog.cs) | Static data: role name → indexes, Kibana spaces, privilege level (`all`/`read`). Add a role by adding one entry here. |
| [RoleBuilder.cs](RoleBuilder.cs) | Pure transform: `RoleDefinition` → `PutRoleRequest` / `PutRoleMappingRequest`. |
| [EsClient.cs](EsClient.cs) | Thin wrapper around `ElasticsearchClient` — connectivity check, existence checks, PUT calls. |
| [HostsFile.cs](HostsFile.cs) | Reads `[ENV]` sections out of the `.hosts` INI file. |
| [Program.cs](Program.cs) | Orchestrates: parse args → load config → connect → diff against existing roles/mappings → apply. |

## Adding a role

Add one line to `RoleCatalog.Data`:

```csharp
["bejoreadnewdomain"] = new(new[] { "new_domain*" }, new[] { "new-domain" }, "read"),
```

For a role that should cover every domain (like `bejo*support`), reuse the `AllIndexes`/`AllSpaces` constants at the top of the file instead of retyping the list. The role name doubles as the role mapping name, so no separate mapping entry is needed.

## Known SDK quirk

The `Elastic.Clients.Elasticsearch` `Fields` type (used for `field_security.grant`/`except`) collapses a 1-element array to a bare string when serialized, which Elasticsearch's role parser rejects (`expected a string array but found VALUE_STRING`). Because of this, roles here don't set `field_security` explicitly — omitting it is Elasticsearch's default (no field restriction), which is functionally identical to `{"grant": ["*"], "except": []}`.
