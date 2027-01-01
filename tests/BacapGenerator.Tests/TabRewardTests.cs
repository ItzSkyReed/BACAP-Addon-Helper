using BacapGenerator.Advancements;
using BacapGenerator.Advancements.Functions;
using BacapGenerator.Advancements.Functions.Trophy;
using BacapGenerator.Advancements.Models;
using BacapGenerator.Common;
using BacapGenerator.Configuration.Exceptions;
using BacapGenerator.Datapacks.Models;
using BacapGenerator.Datapacks.Models.Settings;
using BacapGenerator.Generation;
using BacapGenerator.Io;
using BacapGenerator.Validation.Models;
using BacapGenerator.Validation.Rules;
using Core.DataComponents.Components;
using Core.Items;
using Core.Registries;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace BacapGenerator.Tests;

public sealed class TabRewardTests : IDisposable
{
    private readonly DirectoryInfo _root = Directory.CreateTempSubdirectory();

    public void Dispose() => _root.Delete(recursive: true);

    public static IEnumerable<object[]> Switches =>
        Enumerable.Range(0, 16).Select(i => new object[] { (i & 1) != 0, (i & 2) != 0, (i & 4) != 0, (i & 8) != 0 });

    [Theory]
    [MemberData(nameof(Switches))]
    public void SetupValidationAndDiskAgree(bool messages, bool exp, bool items, bool trophies)
    {
        var adv = Create($"""
            tab_reward_settings:
              adventure:
                generate_messages: {messages}
                generate_exp: {exp}
                generate_items: {items}
                generate_trophies: {trophies}
            """);
        var settings = adv.Datapack.Settings;
        var expected = new[] { exp, items, trophies };
        Assert.Equal(expected, adv.RewardFunctions.Select(f => f.IsEnabled));
        Assert.Equal(expected.Any(value => value), DatapackSettings.HasAnyMissingReward(adv));

        adv.ExpRewardFunction.ExperienceAmount = 10;
        adv.ItemRewardFunction.SetRewardItems([new ItemStack("minecraft:stone")]);
        var trophy = new ItemStack("minecraft:stone");
        trophy.Components.Set(new CustomNameComponent("Test Trophy"));
        adv.TrophyRewardFunction.AddTrophies([new TrophyReward(trophy)]);
        Assert.Equal(trophies, adv.TrophyRewardFunction.Function.Build().Contains("give @s"));
        Assert.Equal(trophies, DatapackFunctionsGenerator.GenerateGrantTrophies([adv]).Build().Contains("rewards:trophy/"));

        AdvancementIoManager.SaveAdvancement(adv);
        Assert.True(adv.MacroFunction.ExistsOnDisk);
        Assert.Equal(messages, adv.MsgFunction.ExistsOnDisk);
        Assert.Equal(messages, adv.MsgFunction.Function.Build().Contains("tellraw"));
        Assert.All(adv.RewardFunctions, f => Assert.False(f.ExistsOnDisk));
        Assert.Equal(expected, adv.RewardFunctions.Select(f => f.IsMissing));
        Assert.Equal(expected.Count(value => value), Validate(adv).Count);

        foreach (var reward in adv.RewardFunctions)
        {
            AdvancementIoManager.SaveRewardFunction(adv, reward);
            Assert.Equal(reward.IsEnabled, reward.Function.Build().Contains("@s"));
        }

        Assert.Equal(expected, adv.RewardFunctions.Select(f => f.ExistsOnDisk));
        Assert.False(DatapackSettings.HasAnyMissingReward(adv));
        Assert.Empty(Validate(adv));
    }

    [Fact]
    public void DisabledFilesSurviveEditsAndExplicitSave()
    {
        var adv = Create("tab_reward_settings:\n  adventure:\n    generate_exp: false");
        var file = adv.ExpRewardFunction.File;
        file.Directory!.Create();
        File.WriteAllText(file.FullName, "# manual content");
        adv.TitleText = "Updated";
        AdvancementIoManager.SaveAdvancement(adv);
        AdvancementIoManager.SaveRewardFunction(adv, adv.ExpRewardFunction);
        Assert.Equal("# manual content", File.ReadAllText(file.FullName));
        Assert.False(DatapackSettings.HasAnyExistingReward(adv));
        Assert.True(adv.ItemRewardFunction.IsMissing);
    }

    [Fact]
    public void MovingBetweenTabsReevaluatesTheCurrentPolicy()
    {
        var adv = Create("tab_reward_settings:\n  mining:\n    generate_exp: false");
        Assert.True(adv.ExpRewardFunction.IsEnabled);
        adv.Tab = BacapTab.Mining;
        Assert.False(adv.ExpRewardFunction.IsEnabled);
        Assert.True(adv.ItemRewardFunction.IsEnabled);
        adv.Tab = BacapTab.Adventure;
        Assert.True(adv.ExpRewardFunction.IsEnabled);
    }

    [Fact]
    public void UnconfiguredTabsRespectRootAndOverrideRules()
    {
        var adv = Create("", "root");
        Assert.All(adv.RewardFunctions, f => Assert.Equal(FunctionMode.Optional, f.Mode));
        Assert.False(DatapackSettings.HasAnyMissingReward(adv));
        adv.IsOverride = true;
        Assert.All(adv.RewardFunctions, f => Assert.Equal(FunctionMode.Inherited, f.Mode));
        Assert.False(adv.MacroFunction.IsRequired);
    }

    [Fact]
    public void CompatibilityOverridesCannotEnableDisabledCategories()
    {
        var adv = Create("""
            parent_datapack_id: parent
            compatibility_addon_settings:
              override_exp_rewards: true
              override_item_rewards: true
              override_msg: false
            tab_reward_settings:
              adventure:
                generate_items: false
            """, type: "compatibility_addon");
        Assert.Equal(FunctionMode.Disabled, adv.ItemRewardFunction.Mode);
        Assert.Equal(FunctionMode.Inherited, adv.TrophyRewardFunction.Mode);
        Assert.True(adv.ExpRewardFunction.IsMissing);
        Assert.Contains("Experience", Assert.Single(Validate(adv)).Message);
    }

    [Fact]
    public void SavingAnEmptyRewardMarksOnlyThatRewardAsConfigured()
    {
        var adv = Create("");
        AdvancementIoManager.SaveRewardFunction(adv, adv.ItemRewardFunction);
        Assert.True(adv.ItemRewardFunction.ExistsOnDisk);
        Assert.False(adv.ItemRewardFunction.IsMissing);
        Assert.True(adv.ExpRewardFunction.IsMissing);
        Assert.True(adv.TrophyRewardFunction.IsMissing);
    }

    [Fact]
    public void UnknownTabIsRejectedDuringConfiguration()
    {
        Assert.Throws<DatapackConfigurationException>(() =>
            Create("tab_reward_settings:\n  typo:\n    generate_items: false"));
    }

    private static List<ValidationIssue> Validate(BacapAdvancement adv)
    {
        var context = new ValidationContext { Datapack = adv.Datapack };
        new RewardFunctionPathRule(new()).Validate(adv, context);
        return context.Diagnostics;
    }

    private BacapAdvancement Create(string yaml, string name = "test", string type = "addon")
    {
        var path = Path.Combine(_root.FullName, "config.yaml");
        File.WriteAllText(path, $"""
            path: '{_root.FullName}'
            type: {type}
            main_namespace: demo
            reward_namespace: rewards
            {yaml}
            """);
        var settings = new ConfigurationBuilder().AddYamlFile(path).Build().Get<DatapackSettings>()!;
        var data = CreateRegistries();
        settings.Validate("demo", data);
        var pack = new Datapack("demo", settings, data);
        var file = new FileInfo(Path.Combine(pack.DatapackDataPath.FullName, $"demo/advancement/adventure/{name}.json"));
        var json = $$"""
            {
              "display": {
                "icon": {"id":"minecraft:stone"},
                "title": {"translate":"Test"},
                "description": {"translate":"Description", "color":"#CCCCCC"}
              },
              "rewards": {"function":"rewards:adventure/{{name}}"}
            }
            """;
        return Assert.IsType<BacapAdvancement>(AdvancementFactory.Create(file, json, pack));
    }

    private MinecraftData CreateRegistries()
    {
        void Write(string name, string json) => File.WriteAllText(Path.Combine(_root.FullName, name + ".json"), json);
        Write("items", """{"stone":{"display_name":"Stone","translation_key":"block.minecraft.stone","stack_size":64}}""");
        Write("blocks", """{"stone":{"display_name":"Stone"}}""");
        Write("potion", """{"water":{"long":false,"strong":false}}""");
        Write("dye_colors", """{"white":{"hex":"ffffff","argb":"ffffffff"}}""");
        Write("entities", """{"pig":{"display_name":"Pig","translation_key":"pig","category":"creature","summonable":true}}""");
        Write("enchantments", """{"silk_touch":1}""");
        foreach (var name in new[] { "text_colors", "trim_material_color" })
            Write(name, """{"white":"#ffffff"}""");
        foreach (var name in new[] { "containers", "trim_list", "effects", "banner_patterns" })
            Write(name, """["test"]""");
        return new MinecraftData(new McRegistryLoader(_root.FullName));
    }
}
