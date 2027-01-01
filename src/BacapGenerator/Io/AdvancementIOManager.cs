using BacapGenerator.Advancements.Functions;
using BacapGenerator.Advancements.Models;
using BacapGenerator.Datapacks.Models.Settings;
using JetBrains.Annotations;

namespace BacapGenerator.Io;

/// <summary>
/// Service responsible for handling all file system operations related to advancements and their reward functions.
/// Centralizes persistence policies based on datapack modes and compatibility overrides.
/// </summary>
public static class AdvancementIoManager
{
    /// <summary>
    /// Persists advancement JSON to disk. If the target is a <see cref="BacapAdvancement"/>,
    /// synchronizes attached function files according to datapack configuration rules.
    /// </summary>
    /// <param name="advancement">The target valid advancement model to persist.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="advancement"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when attempting to save an advancement belonging to a Reference (read-only) datapack.
    /// </exception>
    /// <example>
    /// <code>
    /// // Persists advancement JSON (and attached functions if BACAP)
    /// AdvancementIoManager.SaveAdvancement(validAdvancement);
    /// </code>
    /// </example>
    [PublicAPI]
    public static void SaveAdvancement(ValidAdvancement advancement) => SaveAdvancement(advancement, null);

    private static void SaveAdvancement(ValidAdvancement advancement, BaseFunction? requestedFunction)
    {
        ArgumentNullException.ThrowIfNull(advancement);

        advancement.EnsureMutable();

        if (advancement.Datapack.Settings.DatapackType == DatapackType.Reference)
            throw new InvalidOperationException(
                $"Cannot persist advancement '{advancement.McPath}' because datapack is configured as Reference (read-only).");

        // If it's a BacapAdvancement, ensure in-memory function ASTs are synchronized before disk write
        if (advancement is BacapAdvancement bacap)
            bacap.Sync();

        // Persist Advancement JSON (clean up old file if McPath/filename changed)
        SaveAdvancementJson(advancement);

        // Persist and synchronize attached functions if this is a playable BACAP advancement
        if (advancement is not BacapAdvancement bacapAdv) return;

        foreach (var function in bacapAdv.Functions)
            SynchronizeFunction(function, function == requestedFunction);
    }

    /// <summary>
    /// Deletes the given advancement JSON and all its associated function files from disk.
    /// </summary>
    /// <param name="advancement">The advancement model to delete.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="advancement"/> is <see langword="null"/>.</exception>
    /// <exception cref="InvalidOperationException">
    /// Thrown when attempting to delete an advancement belonging to a Reference (read-only) datapack.
    /// </exception>
    /// <example>
    /// <code>
    /// AdvancementIoManager.DeleteAdvancement(advancement);
    /// </code>
    /// </example>
    [PublicAPI]
    public static void DeleteAdvancement(ValidAdvancement advancement)
    {
        ArgumentNullException.ThrowIfNull(advancement);

        advancement.EnsureMutable();

        // Delete main JSON file (both current and original if path was mutated in memory)
        DeleteIfExists(advancement.OriginalFile);
        DeleteIfExists(advancement.File);

        // Delete all associated reward functions if this is a BACAP advancement
        if (advancement is not BacapAdvancement bacap)
            return;

        foreach (var function in bacap.Functions)
        {
            DeleteIfExists(function.OriginalFile);
            DeleteIfExists(function.File);
        }
    }

    /// <summary>
    /// Explicitly creates or updates a specific reward function on disk and synchronizes the parent advancement.
    /// </summary>
    /// <param name="advancement">The parent BACAP advancement containing the reward function.</param>
    /// <param name="function">The reward function instance to persist.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="advancement"/> is <see langword="null"/>.</exception>
    [PublicAPI]
    public static void SaveRewardFunction(BacapAdvancement advancement, BaseFunction? function)
    {
        ArgumentNullException.ThrowIfNull(advancement);

        if (function is null || !function.IsEnabled)
            return;

        SaveAdvancement(advancement, function);
    }

    /// <summary>
    /// Deletes a specific reward function file from disk and updates the parent advancement.
    /// </summary>
    /// <param name="advancement">The parent BACAP advancement.</param>
    /// <param name="function">The reward function to remove from disk.</param>
    /// <exception cref="ArgumentNullException">Thrown when <paramref name="advancement"/> is <see langword="null"/>.</exception>
    [PublicAPI]
    public static void DeleteRewardFunction(BacapAdvancement advancement, BaseFunction? function)
    {
        ArgumentNullException.ThrowIfNull(advancement);

        if (function is null)
            return;

        DeleteIfExists(function.OriginalFile);
        DeleteIfExists(function.File);

        SaveAdvancement(advancement);
    }

    /// <summary>
    /// Handles physical file creation, movement, and JSON writing for an advancement.
    /// </summary>
    /// <param name="advancement">The advancement whose JSON is being persisted.</param>
    private static void SaveAdvancementJson(ValidAdvancement advancement)
    {
        if (!string.Equals(advancement.OriginalFile.FullName, advancement.File.FullName, StringComparison.OrdinalIgnoreCase))
        {
            DeleteIfExists(advancement.OriginalFile);
            advancement.OriginalFile = advancement.File;
        }

        advancement.File.Directory?.Create();
        File.WriteAllText(advancement.File.FullName, advancement.Advancement.ToJson());
        advancement.File.Refresh();
    }

    private static void SynchronizeFunction(BaseFunction function, bool explicitlyRequested)
    {
        switch (function.Mode)
        {
            case FunctionMode.Disabled:
                return;
            case FunctionMode.Inherited:
                // Preserve the existing cleanup behavior for compatibility overrides.
                DeleteIfExists(function.OriginalFile);
                DeleteIfExists(function.File);
                return;
            case FunctionMode.Automatic:
                WriteFunctionSafely(function);
                return;
            case FunctionMode.Required:
            case FunctionMode.Optional:
                // Empty reward files represent an explicit choice in the setup wizard.
                if (explicitlyRequested || function.ExistsOnDisk || File.Exists(function.OriginalFile.FullName))
                    WriteFunctionSafely(function);
                else
                    function.OriginalFile = function.File;
                return;
        }
    }

    /// <summary>
    /// Writes the function to disk, deleting the old file if the path has changed.
    /// </summary>
    /// <param name="function">The function instance to write.</param>
    private static void WriteFunctionSafely(BaseFunction? function)
    {
        if (function is null)
            return;

        if (!string.Equals(function.OriginalFile.FullName, function.File.FullName, StringComparison.OrdinalIgnoreCase))
        {
            DeleteIfExists(function.OriginalFile);
            function.OriginalFile = function.File;
        }

        function.File.Directory?.Create();
        File.WriteAllText(function.File.FullName, function.Function.Build());
        function.File.Refresh();
    }

    /// <summary>
    /// Safely deletes a file if it exists on disk and refreshes its metadata cache.
    /// </summary>
    /// <param name="fileInfo">The file descriptor to delete.</param>
    private static void DeleteIfExists(FileInfo? fileInfo)
    {
        if (fileInfo is null || !File.Exists(fileInfo.FullName))
            return;

        fileInfo.Delete();
        fileInfo.Refresh();
    }
}