namespace StoresUI.Shared.Attributes;

/// <summary>
/// Specifies a resource key and resource type used to provide a localized display value for a field (commonly an enum field).
/// </summary>
/// <remarks>
/// This attribute is used to decorate enum fields with localization metadata. When applied, it associates
/// a field with a specific resource string key and the type containing the resource strings (typically
/// a generated .resx designer class). This enables the retrieval of localized display names for enum
/// values at runtime.
/// 
/// Example usage:
/// <code>
/// public enum Status
/// {
///     [ResourceDisplay("StatusActive", typeof(Resources))]
///     Active,
///     
///     [ResourceDisplay("StatusInactive", typeof(Resources))]
///     Inactive
/// }
/// </code>
/// </remarks>
[AttributeUsage(AttributeTargets.Field)]
public sealed class ResourceDisplayAttribute : Attribute
{
    /// <summary>
    /// Gets the <see cref="Type"/> that contains the resource strings.
    /// </summary>
    /// <value>
    /// A <see cref="Type"/> representing a class (typically a generated .resx designer class) that contains
    /// localized resource strings accessible via public static properties.
    /// </value>
    public Type ResourceType { get; }

    /// <summary>
    /// Gets the key identifying the resource string within <see cref="ResourceType"/>.
    /// </summary>
    /// <value>
    /// A string representing the name of the public static property in <see cref="ResourceType"/> that contains
    /// the localized display value.
    /// </value>
    public string ResourceKey { get; }

    /// <summary>
    /// Initializes a new instance of the <see cref="ResourceDisplayAttribute"/> class.
    /// </summary>
    /// <param name="resourceKey">The key identifying the resource string within <paramref name="resourceType"/>.
    /// This should correspond to a public static property name in the resource type.</param>
    /// <param name="resourceType">The <see cref="Type"/> that contains the resource strings. This is typically
    /// a generated .resx designer class with public static string properties.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="resourceKey"/> or <paramref name="resourceType"/> is null.</exception>
    public ResourceDisplayAttribute(string resourceKey, Type resourceType)
    {
        ResourceKey = resourceKey;
        ResourceType = resourceType;
    }
}
