namespace RolesAndMappings;

public sealed record RoleDefinition(string[] Indexes, string[] Spaces, string Privilege);

/// <summary>Direct port of the colleague's Python DATA dict, plus the two "default" roles
/// that existed in the target role list but were missing from the original script.</summary>
public static class RoleCatalog
{
    private static readonly string[] AllIndexes =
    {
        "product_management*", "label_management*", "human_resource_management*",
        "genomic_management*", "farm_management*", "datawarehouse*", "common*",
    };

    private static readonly string[] AllSpaces =
    {
        "bejo", "label-management", "human-resource-management",
        "genomic_management", "farm-management", "data-warehouse", "common",
    };

    public static readonly IReadOnlyDictionary<string, RoleDefinition> Data = new Dictionary<string, RoleDefinition>
    {
        ["bejowritesupport"] = new(AllIndexes, AllSpaces, "all"),
        ["bejowritelabelmanagement"] = new(new[] { "label_management*" }, new[] { "label-management" }, "all"),
        ["bejowritehumanresourcemanagement"] = new(new[] { "human_resource_management*" }, new[] { "human-resource-management" }, "all"),
        ["bejowritegenomicmanagement"] = new(new[] { "genomic_management*" }, new[] { "genomic_management" }, "all"),
        ["bejowritefarmmanagement"] = new(new[] { "farm_management*" }, new[] { "farm-management" }, "all"),
        ["bejowritedatawarehouse"] = new(new[] { "datawarehouse*" }, new[] { "data-warehouse" }, "all"),
        ["bejowritecommon"] = new(new[] { "common*" }, new[] { "common" }, "all"),
        ["bejowriteproductmanagement"] = new(new[] { "product_management*" }, new[] { "bejo" }, "all"),
        ["bejowritedefault"] = new(new[] { "default*" }, new[] { "default" }, "all"),

        ["bejoreadsupport"] = new(AllIndexes, AllSpaces, "read"),
        ["bejoreadlabelmanagement"] = new(new[] { "label_management*" }, new[] { "label-management" }, "read"),
        ["bejoreadhumanresourcemanagement"] = new(new[] { "human_resource_management*" }, new[] { "human-resource-management" }, "read"),
        ["bejoreadgenomicmanagement"] = new(new[] { "genomic_management*" }, new[] { "genomic_management" }, "read"),
        ["bejoreadfarmmanagement"] = new(new[] { "farm_management*" }, new[] { "farm-management" }, "read"),
        ["bejoreaddatawarehouse"] = new(new[] { "datawarehouse*" }, new[] { "data-warehouse" }, "read"),
        ["bejoreadcommon"] = new(new[] { "common*" }, new[] { "common" }, "read"),
        ["bejoreadproductmanagement"] = new(new[] { "product_management*" }, new[] { "bejo" }, "read"),
        ["bejoreaddefault"] = new(new[] { "default*" }, new[] { "default" }, "read"),
    };
}
