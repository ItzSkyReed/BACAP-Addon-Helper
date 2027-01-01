using System.Text.RegularExpressions;
using BacapGenerator.Common;
using BacapGenerator.Configuration.Exceptions;
using JetBrains.Annotations;
using Microsoft.Extensions.Configuration;

namespace BacapGenerator.Datapacks.Models.Settings;

/// <summary>
/// Represents a user-defined settings for reward in tabs.
/// </summary>
public sealed partial class TabRewardSettings
{
    /// <summary>
    /// Whatever generate messages for advancements in this tab or not
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("generate_messages")]
    public required bool GenerateMessages { get; init; } = true;

    /// <summary>
    /// Whatever generate messages for advancements in this tab or not
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("generate_exp")]
    public required bool GenerateExperienceRewards { get; init; } = true;

    /// <summary>
    /// Whatever generate messages for advancements in this tab or not
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("generate_exp")]
    public required bool GenerateItemRewards { get; init; } = true;

    /// <summary>
    /// Whatever generate messages for advancements in this tab or not
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("generate_exp")]
    public required bool GenerateTrophyRewards { get; init; } = true;
}