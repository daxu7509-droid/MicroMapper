namespace MicroMapper;

/// <summary>Marks a partial mapper type for source-generated implementations.</summary>
[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class MapperAttribute : Attribute
{
}

/// <summary>Maps one source member to a destination member by name.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
public sealed class MapPropertyAttribute(string source, string destination) : Attribute
{
    /// <summary>Gets the source member name.</summary>
    public string Source { get; } = source;

    /// <summary>Gets the destination member name.</summary>
    public string Destination { get; } = destination;
}

/// <summary>Leaves a writable destination property at its constructor or type default.</summary>
[AttributeUsage(AttributeTargets.Method, AllowMultiple = true, Inherited = false)]
public sealed class MapIgnoreAttribute(string destination) : Attribute
{
    /// <summary>Gets the destination property name.</summary>
    public string Destination { get; } = destination;
}
