using System.Diagnostics.CodeAnalysis;

namespace Common.Utility.Models.Configs;

[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.All)]
public class ApiSettings
{
    public ApiSettings() { }

    public string BaseUrl { get; set; } = string.Empty;
    public string ImportExcelSampleFileUrl { get; set; } = string.Empty;
}
