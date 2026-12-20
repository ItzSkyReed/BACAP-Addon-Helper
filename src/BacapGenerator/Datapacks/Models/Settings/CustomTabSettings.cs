using System.Text.RegularExpressions;
using BacapGenerator.Common;
using BacapGenerator.Configuration.Exceptions;
using JetBrains.Annotations;
using Microsoft.Extensions.Configuration;

namespace BacapGenerator.Datapacks.Models.Settings;

/// <summary>
/// Represents a user-defined advancement tab.
/// </summary>
public sealed partial class CustomTabSettings
{
    /// <summary>
    /// Gets the human-readable display name of the tab.
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("display_name")]
    public string DisplayName { get; init; } = string.Empty;

    /// <summary>
    /// Gets the hexadecimal color associated with the tab.
    /// </summary>
    [PublicAPI]
    [ConfigurationKeyName("color")]
    public string Color { get; init; } = string.Empty;

    /// <summary>
    /// Validates the configuration and creates an advancement tab.
    /// </summary>
    internal BacapTab ToTab(string datapackId, string folderName)
    {
        if (string.IsNullOrWhiteSpace(folderName)
            || folderName is "." or ".."
            || !FolderNameRegex().IsMatch(folderName))
        {
            throw new DatapackConfigurationException(
                datapackId,
                DatapackErrorKind.InvalidTabConfiguration,
                $"Invalid custom tab folder name '{folderName}' in datapack '{datapackId}'. " +
                "Allowed characters are lowercase letters, digits, underscores, dots and hyphens.",
                folderName);
        }

        if (string.IsNullOrWhiteSpace(DisplayName))
        {
            throw new DatapackConfigurationException(
                datapackId,
                DatapackErrorKind.InvalidTabConfiguration,
                $"Custom tab '{folderName}' in datapack '{datapackId}' is missing 'display_name'.",
                $"custom_tabs.{folderName}.display_name");
        }

        if (string.IsNullOrWhiteSpace(Color)
            || !ColorRegex().IsMatch(Color.Trim()))
        {
            throw new DatapackConfigurationException(
                datapackId,
                DatapackErrorKind.InvalidTabConfiguration,
                $"Invalid color '{Color}' for custom tab '{folderName}' in datapack '{datapackId}'. " +
                "Expected a hexadecimal color in #RRGGBB format.",
                $"custom_tabs.{folderName}.color");
        }

        return new BacapTab(
            folderName,
            DisplayName.Trim(),
            Color.Trim().ToUpperInvariant());
    }

    [GeneratedRegex(@"\A[a-z0-9_.-]+\z")]
    private static partial Regex FolderNameRegex();

    [GeneratedRegex(@"\A#[0-9a-fA-F]{6}\z")]
    private static partial Regex ColorRegex();
}