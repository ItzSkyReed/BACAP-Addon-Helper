using BacapGenerator.Advancements.Functions;
using BacapGenerator.Advancements.Models;
using BacapGenerator.Datapacks;
using BacapGenerator.Datapacks.Models;
using BacapGenerator.Datapacks.Models.Settings;
using Spectre.Console;
using UI.Actions.Advancements.Functions;
using UI.Interfaces;
using UI.Styling;

namespace UI.Actions.Advancements;

/// <summary>
/// Scans editable BACAP advancements lacking mandatory reward function files and guides the user
/// sequentially through Experience, Item, and Trophy setup wizards for whichever files are strictly required,
/// adhering to compatibility addon override configurations.
/// </summary>
/// <param name="registry">The registry containing loaded datapack instances.</param>
public class AdvancementFunctionsSetupAction(DatapackRegistry registry) : IManageAdvancementsAction
{
    public string Title => "Reward Setup (Missing Rewards)";

    /// <summary>
    /// Executes the batch reward configuration pipeline over all eligible advancements with missing required reward files.
    /// </summary>
    /// <returns>A completed <see cref="Task"/> representing the asynchronous operation.</returns>
    public async Task ExecuteAsync()
    {
        // Collect only advancements where required reward files are physically missing on disk
        var targetAdvancements = registry.Values
            .Where(dp => dp.Settings.IsRewardModifiableAddon())
            .SelectMany(dp => dp.Advancements.OfType<BacapAdvancement>())
            .Where(adv => DatapackSettings.HasAnyMissingReward(adv))
            .ToList();

        if (targetAdvancements.Count == 0)
        {
            TuiTheme.ShowWarning("No editable BACAP advancements with missing required reward files were found.");
            TuiTheme.WaitForKey();
            return;
        }

        const string configureChoice = "Configure missing rewards";
        const string skipChoice = "Skip this advancement";
        const string abortChoice = "Stop and exit wizard";

        for (var i = 0; i < targetAdvancements.Count; i++)
        {
            var advancement = targetAdvancements[i];
            var stepNumber = i + 1;
            var totalSteps = targetAdvancements.Count;

            RenderAdvancementSummary(advancement, stepNumber, totalSteps);

            var userChoice = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Choose next step:")
                    .AddChoices(configureChoice, skipChoice, abortChoice));

            switch (userChoice)
            {
                case abortChoice:
                    return;

                case skipChoice:
                    continue;
            }

            if (advancement.ExpRewardFunction.IsMissing)
                await new ChangeExpAction(advancement).ExecuteAsync();

            if (advancement.ItemRewardFunction.IsMissing)
            {
                RenderAdvancementSummary(advancement, stepNumber, totalSteps);
                await new ChangeItemAction(advancement).ExecuteAsync();
            }

            if (advancement.TrophyRewardFunction.IsMissing)
            {
                RenderAdvancementSummary(advancement, stepNumber, totalSteps);
                await new ChangeTrophyAction(advancement).ExecuteAsync();
            }
        }

        TuiTheme.ShowSuccess("All selected advancements have been processed successfully.");
        TuiTheme.WaitForKey();
    }

    /// <summary>
    /// Flushes residual input buffer and renders an informative summary card for the active advancement.
    /// </summary>
    /// <param name="advancement">The advancement being displayed.</param>
    /// <param name="stepNumber">Current index in the batch sequence (1-based).</param>
    /// <param name="totalSteps">Total number of advancements in the batch sequence.</param>
    private static void RenderAdvancementSummary(
        BacapAdvancement advancement,
        int stepNumber,
        int totalSteps)
    {
        while (Console.KeyAvailable)
            Console.ReadKey(intercept: true);

        var expStatus = FormatRewardStatus(advancement.ExpRewardFunction, advancement.IsOverride);
        var itemStatus = FormatRewardStatus(advancement.ItemRewardFunction, advancement.IsOverride);
        var trophyStatus = FormatRewardStatus(advancement.TrophyRewardFunction, advancement.IsOverride);

        TuiTheme.RenderHeader(Markup.Escape($"Reward Setup [{stepNumber}/{totalSteps}]"));

        var infoTable = new Table()
            .Border(TableBorder.None)
            .HideHeaders()
            .AddColumn("Label", c => c.PadRight(2))
            .AddColumn("Value")
            .AddRow($"[{TuiTheme.TablePropertyColor}]Title:[/]", $"[white]{Markup.Escape(advancement.TitleText)}[/]")
            .AddRow($"[{TuiTheme.TablePropertyColor}]Description:[/]", $"[Gray84]{Markup.Escape(advancement.CleanDescriptionText)}[/]")
            .AddRow($"[{TuiTheme.TablePropertyColor}]Tab:[/]",
                $"[{advancement.Tab.Color}]■[/] [white]{Markup.Escape(advancement.Tab.DisplayName)}[/]")
            .AddRow($"[{TuiTheme.TablePropertyColor}]Tier:[/]", $"[{advancement.Tier.Color}]{advancement.Tier.DisplayName}[/]")
            .AddRow($"[{TuiTheme.TablePropertyColor}]McPath:[/]", $"[cyan]{Markup.Escape(advancement.McPath)}[/]")
            .AddEmptyRow()
            .AddRow($"[{TuiTheme.TablePropertyColor}]Experience:[/]", expStatus)
            .AddRow($"[{TuiTheme.TablePropertyColor}]Items:[/]", itemStatus)
            .AddRow($"[{TuiTheme.TablePropertyColor}]Trophies:[/]", trophyStatus);

        AnsiConsole.Write(new Panel(infoTable)
            .Header("[yellow]Advancement Summary[/]")
            .BorderColor(Color.Grey));
    }

    /// <summary>
    /// Formats the UI status label accurately distinguishing between configured, inherited, missing, and disabled states.
    /// </summary>
    /// <param name="function">The reward function being displayed.</param>
    /// <param name="isOverride">Whether this advancement overrides a parent datapack definition.</param>
    /// <returns>A formatted markup string representing the operational status.</returns>
    private static string FormatRewardStatus(BaseFunction function, bool isOverride) => function.Mode switch
    {
        FunctionMode.Disabled => "[Gray70]Disabled[/]",
        FunctionMode.Inherited => "[Gray84]Inherited (Parent)[/]",
        _ when function.ExistsOnDisk => isOverride ? "[green]Overridden[/]" : "[green]Configured[/]",
        FunctionMode.Optional => "[Gray84]Optional[/]",
        _ => "[red]Missing[/]"
    };
}