using System.Text.Json.Serialization;

namespace UnifiedPlatform.WebApi.Modules.SoftwareDeployment.ViewModels;

public class PDQDevice
{
    [JsonPropertyName("id")]
    public required string Id { get; init; }

    [JsonPropertyName("name")]
    public required string Name { get; init; }

    [JsonPropertyName("ipAddress")]
    public string? IpAddress { get; set; }

    [JsonPropertyName("timezone")]
    public string? Timezone { get; set; }

    [JsonPropertyName("smbVersionOne")]
    public bool SmbVersionOne { get; set; }

    [JsonPropertyName("memory")]
    public int Memory { get; set; }

    [JsonPropertyName("osFullName")]
    public string? OsFullName { get; set; }

    [JsonPropertyName("osVersion")]
    public string? OsVersion { get; set; }

    [JsonPropertyName("os")]
    public string? Os { get; set; }

    [JsonPropertyName("insertedAt")]
    public string? InsertedAt { get; set; }

    [JsonPropertyName("systemVersion")]
    public string? SystemVersion { get; set; }

    [JsonPropertyName("lastBootUpTime")]
    public string? LastBootUpTime { get; set; }

    [JsonPropertyName("servicePack")]
    public string? ServicePack { get; set; }

    [JsonPropertyName("family")]
    public string? Family { get; set; }

    [JsonPropertyName("requireReboot")]
    public bool RequireReboot { get; set; }

    [JsonPropertyName("chassis")]
    public string? Chassis { get; set; }

    [JsonPropertyName("dotNetVersions")]
    public string? DotNetVersions { get; set; }

    [JsonPropertyName("currentUser")]
    public string? CurrentUser { get; set; }

    [JsonPropertyName("sku")]
    public string? Sku { get; set; }

    [JsonPropertyName("biosVersion")]
    public string? BiosVersion { get; set; }

    [JsonPropertyName("biosManufacturer")]
    public string? BiosManufacturer { get; set; }

    [JsonPropertyName("biosAssetTag")]
    public string? BiosAssetTag { get; set; }

    [JsonPropertyName("architecture")]
    public string? Architecture { get; set; }

    [JsonPropertyName("manufacturer")]
    public string? Manufacturer { get; set; }

    [JsonPropertyName("lastUser")]
    public string? LastUser { get; set; }

    [JsonPropertyName("powershellVersion")]
    public string? PowershellVersion { get; set; }

    [JsonPropertyName("freePercent")]
    public int FreePercent { get; set; }

    [JsonPropertyName("updatedAt")]
    public string? UpdatedAt { get; set; }

    [JsonPropertyName("lastUserShortName")]
    public string? LastUserShortName { get; set; }

    [JsonPropertyName("model")]
    public string? Model { get; set; }

    [JsonPropertyName("publicIpAddress")]
    public string? PublicIpAddress { get; set; }

    [JsonPropertyName("osInstallDate")]
    public string? OsInstallDate { get; set; }

    [JsonPropertyName("osProductType")]
    public string? OsProductType { get; set; }

    [JsonPropertyName("hostname")]
    public string? Hostname { get; set; }

    [JsonPropertyName("macAddress")]
    public string? MacAddress { get; set; }

    [JsonPropertyName("serialNumber")]
    public string? SerialNumber { get; set; }
}
