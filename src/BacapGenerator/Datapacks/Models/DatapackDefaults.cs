using BacapGenerator.Advancements.Models;
using BacapGenerator.Common;
using Core.Advancements.Models;

namespace BacapGenerator.Datapacks.Models;

/// <summary>
/// Represents the visual settings for a specific advancement tier announcement.
/// </summary>
public record AdvancementMessageSettingsEntry
{
    /// <summary>
    /// Completion message translation key.
    /// </summary>
    /// <example>
    /// %1$s has found the hidden advancement %2$s%3$s%4$s
    /// </example>
    public required string TranslationKey { get; init; }

    /// <summary>
    /// Color of the title of advancement.
    /// </summary>
    public required string TitleColor { get; init; }

    /// <summary>
    /// Color of the description of advancement.
    /// </summary>
    public required string DescriptionColor { get; init; }
}

/// <summary>
/// Represents visual and structural constraints associated with a specific BACAP tier.
/// </summary>
/// <param name="TitleColorInTrophy">Color of the advancement title in the trophy lore.</param>
/// <param name="Frame">The Minecraft display frame assigned to this tier.</param>
/// <param name="DescriptionColor">Color of the advancement description in the advancement JSON.</param>
/// <param name="IsHidden">Indicates whether the advancement should be visually hidden from the tree.</param>
/// <param name="RequiredTab">The specific tab required by this tier, or <see langword="null"/> if universal.</param>
public readonly record struct BacapTierProfile(
    string DescriptionColor,
    string TitleColorInTrophy,
    bool IsHidden = false,
    AdvancementFrame? Frame = null,
    BacapTab? RequiredTab = null
);

/// <summary>
/// Provides default tier announcements and domain metadata for datapacks.
/// </summary>
public static class DatapackDefaults
{
    public const string AdvancementsScoreboard = "bac_advancements";
    public const string PointsScoreboard = "bac_advancements_points";
    public const string CoopBaseScoreboard = "bac_obtained";
    public const string PointsValuesScoreboard = "bac_points";

    public const string UpdateScoreFileName = "update_score";
    public const string UpdatePointsFileName = "update_points";
    public const string CoopUpdateFileName = "coop_update";
    public const string CoopTeamUpdateFileName = "coop_update_team";
    public const string GrandTrophiesFileName = "grant_trophies";

    public const string BacapFanpacksNamespace = "bacap_fanpacks";

    // Dividers in timers, stat triggers etc
    public const string DefaultDivider = "                                             ";
    public const string DefaultDividerColor = "dark_gray";

    private const string TabCompletionMessage =
        "%1$s has completed every advancement in the %2$s tab, earning them the advancement %3$s%4$s%5$s";

    private sealed record TierDefinition(
        string TechnicalName,
        string DisplayName,
        string UiColor,
        BacapTierProfile Profile,
        AdvancementMessageSettingsEntry Message);

    // Allocate each definition once. Only override colors that differ from the base Minecraft color.
    private static TierDefinition Define(
        string technicalName,
        string displayName,
        string minecraftColor,
        string translationKey,
        AdvancementFrame? frame = null,
        string? uiColor = null,
        string? messageDescriptionColor = null,
        string? titleColorInTrophy = null,
        bool isHidden = false,
        BacapTab? requiredTab = null)
    {
        return new TierDefinition(
            technicalName,
            displayName,
            uiColor ?? minecraftColor,
            new BacapTierProfile(
                DescriptionColor: minecraftColor,
                TitleColorInTrophy: titleColorInTrophy ?? minecraftColor,
                IsHidden: isHidden,
                Frame: frame,
                RequiredTab: requiredTab),
            new AdvancementMessageSettingsEntry
            {
                TranslationKey = translationKey,
                TitleColor = minecraftColor,
                DescriptionColor = messageDescriptionColor ?? minecraftColor
            });
    }

    private static readonly TierDefinition Root = Define(
        "root", "Root", "#CCCCCC", string.Empty,
        frame: AdvancementFrame.Task);

    private static readonly TierDefinition TaskTier = Define(
        "task", "Task", "green",
        "%1$s has made the advancement %2$s%3$s%4$s",
        frame: AdvancementFrame.Task,
        uiColor: "#55FF55",
        messageDescriptionColor: "#49DB49");

    private static readonly TierDefinition Goal = Define(
        "goal", "Goal", "#75E1FF",
        "%1$s has reached the goal %2$s%3$s%4$s",
        frame: AdvancementFrame.Goal,
        messageDescriptionColor: "#63BDD7");

    private static readonly TierDefinition Challenge = Define(
        "challenge", "Challenge", "dark_purple",
        "%1$s has completed the challenge %2$s%3$s%4$s",
        frame: AdvancementFrame.Challenge,
        uiColor: "#AA00AA",
        messageDescriptionColor: "#C900C7",
        titleColorInTrophy: "light_purple");

    private static readonly TierDefinition SuperChallenge = Define(
        "super_challenge", "Super Challenge", "#FF2A2A",
        "%1$s has completed the super challenge %2$s%3$s%4$s",
        frame: AdvancementFrame.Challenge,
        messageDescriptionColor: "#DC2727",
        requiredTab: BacapTab.Challenges);

    private static readonly TierDefinition Milestone = Define(
        "milestone", "Milestone", "yellow", TabCompletionMessage,
        frame: AdvancementFrame.Goal,
        uiColor: "#FFFF55",
        messageDescriptionColor: "#E5E74F",
        requiredTab: BacapTab.Bacap);

    private static readonly TierDefinition AdvancementLegend = Define(
        "advancement_legend", "Advancement Legend", "gold", TabCompletionMessage,
        frame: AdvancementFrame.Challenge,
        uiColor: "#FFAA00",
        requiredTab: BacapTab.Bacap);

    // Hidden advancements retain their original frame.
    private static readonly TierDefinition Hidden = Define(
        "hidden", "Hidden", "light_purple",
        "%1$s has found the hidden advancement %2$s%3$s%4$s",
        uiColor: "#FF55FF",
        messageDescriptionColor: "#DE4ADC",
        titleColorInTrophy: "#FFAEFF",
        isHidden: true);

    private static TierDefinition GetDefinition(BacapAdvancementTier tier) => tier switch
    {
        BacapAdvancementTier.Root => Root,
        BacapAdvancementTier.Task => TaskTier,
        BacapAdvancementTier.Goal => Goal,
        BacapAdvancementTier.Challenge => Challenge,
        BacapAdvancementTier.SuperChallenge => SuperChallenge,
        BacapAdvancementTier.Milestone => Milestone,
        BacapAdvancementTier.AdvancementLegend => AdvancementLegend,
        BacapAdvancementTier.Hidden => Hidden,
        _ => throw new ArgumentOutOfRangeException(nameof(tier), tier, "Unsupported advancement tier.")
    };

    extension(BacapAdvancementTier tier)
    {
        public string TechnicalName => GetDefinition(tier).TechnicalName;
        public string DisplayName => GetDefinition(tier).DisplayName;

        /// <summary>Hex color used by Spectre.Console.</summary>
        public string Color => GetDefinition(tier).UiColor;

        /// <summary>Base Minecraft color used by the advancement description and announcement title.</summary>
        public string MinecraftColor => GetDefinition(tier).Profile.DescriptionColor;

        /// <summary>Color of the advancement title below the trophy description.</summary>
        public string TitleColorInTrophy => GetDefinition(tier).Profile.TitleColorInTrophy;
    }

    extension(BacapAdvancementTier tier)
    {
        public AdvancementMessageSettingsEntry GetDefaultMessage() =>
            GetDefinition(tier).Message;

        public BacapTierProfile GetTierProfile() =>
            GetDefinition(tier).Profile;
    }
}
