namespace BacapGenerator.Advancements.Functions;

/// <summary>How the helper manages one advancement function in the current datapack.</summary>
public enum FunctionMode
{
    /// <summary>Leave the file untouched.</summary>
    Disabled,
    /// <summary>Use the parent datapack's function.</summary>
    Inherited,
    /// <summary>Create or update the file on every save.</summary>
    Automatic,
    /// <summary>Offer setup when missing, but only create the file on explicit save.</summary>
    Required,
    /// <summary>Allow manual editing without reporting a missing file.</summary>
    Optional
}
