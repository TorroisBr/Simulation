using Avalonia.Automation;
using Avalonia.Controls;
using Avalonia.Headless;
using Dungeon.Core;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture, Category("Headless")]
public sealed class CryptGenerationHeadlessTests
{
    [Avalonia.Headless.NUnit.AvaloniaTest]
    public void CryptProfile_IsSelectableAndKeepsExistingDefaultAndDescriptions()
    {
        var viewModel = TestSupport.CreateViewModel();
        var window = new MainWindow(Array.Empty<string>(), viewModel);
        var options = window.GenerationProfileSelector.ItemsSource!.Cast<ComboBoxItem>().ToArray();

        Assert.That(viewModel.GenerationProfile, Is.EqualTo(DungeonGenerationProfile.Branching));
        Assert.That(options.Select(item => item.Tag), Is.EqualTo(new object[]
        {
            DungeonGenerationProfile.Comb, DungeonGenerationProfile.Branching,
            DungeonGenerationProfile.Looped, DungeonGenerationProfile.Crypt
        }));
        Assert.That(options[3].Content?.ToString(), Is.EqualTo(nameof(DungeonGenerationProfile.Crypt)));
        Assert.That(ToolTip.GetTip(options[3])?.ToString(), Does.Contain("mandatory Burial Chamber"));

        window.GenerationProfileSelector.SelectedItem = options[3];

        Assert.That(viewModel.GenerationProfile, Is.EqualTo(DungeonGenerationProfile.Crypt));
        Assert.That(viewModel.GenerationProfileDescription, Does.Contain("mandatory Burial Chamber"));
        Assert.That(ToolTip.GetTip(window.GenerationProfileSelector)?.ToString(), Does.Contain("mandatory Burial Chamber"));
    }
}
