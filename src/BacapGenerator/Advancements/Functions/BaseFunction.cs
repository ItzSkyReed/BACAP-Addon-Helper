using BacapGenerator.Advancements.Functions.Trophy;
using BacapGenerator.Advancements.Models;
using BacapGenerator.Datapacks.Models.Settings;
using Core.McFunctions.Models;
using JetBrains.Annotations;

namespace BacapGenerator.Advancements.Functions;

/// <summary>
/// Base class for the functions attached to a BACAP advancement.
/// </summary>
public abstract class BaseFunction
{
    protected BacapAdvancement BacapAdvancement { get; }

    [PublicAPI]
    public McFunction Function { get; set; }

    /// <summary>
    /// Gets the original file path before any unsaved modifications.
    /// Used by the IO Manager to clean up old files when paths are changed.
    /// </summary>
    public FileInfo OriginalFile { get; internal set; }

    /// <summary>
    /// Gets or sets the intended file path. Changing this does NOT affect the file system immediately.
    /// </summary>
    [PublicAPI]
    public FileInfo File { get; set; }

    internal BaseFunction(FileInfo file, McFunction parsedFunction, BacapAdvancement bacapAdvancement)
    {
        ArgumentNullException.ThrowIfNull(file);
        ArgumentNullException.ThrowIfNull(parsedFunction);
        ArgumentNullException.ThrowIfNull(bacapAdvancement);

        BacapAdvancement = bacapAdvancement;

        File = file;
        OriginalFile = file;

        Function = parsedFunction;
    }

    /// <summary>
    /// Updates the function's internal AST state based on the current state of the parent Advancement.
    /// </summary>
    [PublicAPI]
    public void Update()
    {
        if (IsEnabled)
            UpdateCore();
    }

    protected abstract void UpdateCore();

    // Resolve on demand because the editor can change the tab and overrides are linked after loading.
    public FunctionMode Mode
    {
        get
        {
            if (BacapAdvancement.IsReadOnly)
                return FunctionMode.Disabled;

            var settings = BacapAdvancement.Datapack.Settings;
            var tab = settings.TabRewardSettings.GetValueOrDefault(BacapAdvancement.Tab, TabRewardSettings.Default);
            var overrides = settings.CompatibilityAddonSettings;

            var (enabled, localOverride) = this switch
            {
                MacroFunction => (true, false),
                MsgFunction => (tab.GenerateMessages, overrides.IsOverridedMsg),
                ExpRewardFunction => (tab.GenerateExperienceRewards, overrides.IsOverridedExpRewards),
                ItemRewardFunction => (tab.GenerateItemRewards, overrides.IsOverridedItemRewards),
                TrophyRewardFunction => (tab.GenerateTrophyRewards, overrides.IsOverridedTrophyRewards),
                _ => throw new InvalidOperationException($"Unknown function type {GetType().Name}.")
            };

            if (!enabled)
                return FunctionMode.Disabled;
            if ((BacapAdvancement.IsOverride || settings.DatapackType == DatapackType.CompatibilityAddon) && !localOverride)
                return FunctionMode.Inherited;
            if (this is MacroFunction or MsgFunction)
                return FunctionMode.Automatic;

            return BacapAdvancement.Tier == BacapAdvancementTier.Root ? FunctionMode.Optional : FunctionMode.Required;
        }
    }

    public bool IsEnabled => Mode is not (FunctionMode.Disabled or FunctionMode.Inherited);
    public bool IsRequired => Mode is FunctionMode.Automatic or FunctionMode.Required;
    public bool ExistsOnDisk => System.IO.File.Exists(File.FullName);
    public bool IsMissing => IsRequired && !ExistsOnDisk;

    public override string ToString() => $"{GetType().Name}({File.Name})";
}