using JetBrains.Annotations;
using Microsoft.Extensions.Configuration;

namespace BacapGenerator.Datapacks.Models.Settings;

/// <summary>Per-tab switches. Omitted switches keep the datapack defaults.</summary>
public sealed class TabRewardSettings
{
    internal static TabRewardSettings Default { get; } = new();

    [PublicAPI]
    [ConfigurationKeyName("generate_messages")]
    public bool GenerateMessages { get; init; } = true;

    [PublicAPI]
    [ConfigurationKeyName("generate_exp")]
    public bool GenerateExperienceRewards { get; init; } = true;

    [PublicAPI]
    [ConfigurationKeyName("generate_items")]
    public bool GenerateItemRewards { get; init; } = true;

    [PublicAPI]
    [ConfigurationKeyName("generate_trophies")]
    public bool GenerateTrophyRewards { get; init; } = true;
}
