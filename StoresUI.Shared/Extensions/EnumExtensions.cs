using StoresUI.Shared.Attributes;
using System.Reflection;

namespace StoresUI.Shared.Extensions;

/// <summary>
/// Provides extension methods for working with <see cref="Enum"/> values.
/// </summary>
/// <remarks>
/// This class contains utility methods that enhance enum functionality, particularly
/// for scenarios where enums are decorated with custom attributes like <see cref="ResourceDisplayAttribute"/>
/// to support localized or resource-based display text.
/// </remarks>
public static class EnumExtensions
{
    /// <summary>
    /// Retrieves localized or resource-based display text for an enum value.
    /// </summary>
    /// <param name="value">
    /// The enum value to retrieve display text for. Must not be null.
    /// </param>
    /// <returns>
    /// The localized text from the resource property specified by the <see cref="ResourceDisplayAttribute"/>
    /// if the enum member is decorated with the attribute and the resource can be resolved;
    /// otherwise, returns the enum member's name as a string.
    /// </returns>
    /// <exception cref="ArgumentNullException">
    /// Thrown when <paramref name="value"/> is null.
    /// </exception>
    /// <remarks>
    /// This method performs the following steps:
    /// 1. Validates that the enum value is not null
    /// 2. Resolves the enum member by its string name representation
    /// 3. Checks if the member is decorated with <see cref="ResourceDisplayAttribute"/>
    /// 4. Attempts to retrieve the value from the static property specified in the attribute
    /// 5. Falls back to the enum member name if any step fails
    /// 
    /// The method supports both public and non-public static resource properties.
    /// </remarks>
    public static string GetResourceText(this Enum value)
    {
        ArgumentNullException.ThrowIfNull(value);

        // Resolve the enum member by name (handles standard enum-to-member mapping)
        var memberName = value.ToString();
        var members = value.GetType().GetMember(memberName);
        var member = members.FirstOrDefault();

        // If we couldn't find a corresponding member, return the raw name
        if (member == null)
            return memberName;

        // Try to find the ResourceDisplayAttribute on the member
        var attribute = member
            .GetCustomAttributes(typeof(ResourceDisplayAttribute), false)
            .Cast<ResourceDisplayAttribute>()
            .FirstOrDefault();

        // If attribute is not present, return the raw enum name
        if (attribute == null)
            return memberName;

        // Try to find the property on the provided resource type.
        // Allow both public and non-public static properties.
        var property = attribute.ResourceType?.GetProperty(
            attribute.ResourceKey,
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic);

        // If property exists, attempt to read its value (static property -> null instance)
        var resolved = property?.GetValue(null)?.ToString();

        // Fall back to the enum name if resolution failed
        return resolved ?? memberName;
    }
}
