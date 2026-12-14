using Dungeon.Core;
using Dungeon.ProjectFiles;
using NUnit.Framework;

namespace Dungeon.Studio.Tests;

[TestFixture, Category("Unit")]
public sealed class StudioViewModelTests
{
    [Test]
    public async Task GenerateCommand_ValidatesSeed_AndPublishesEditorState()
    {
        var viewModel = TestSupport.CreateViewModel();
        viewModel.Seed = "not-a-number";

        await viewModel.GenerateAsync();

        Assert.That(viewModel.HasDocument, Is.False);
        Assert.That(viewModel.StatusIsError, Is.True);
        Assert.That(viewModel.StatusText, Does.Contain("signed 64-bit"));

        viewModel.Seed = "42";
        await viewModel.GenerateAsync();

        Assert.That(viewModel.HasDocument, Is.True);
        Assert.That(viewModel.Document!.Origin.Seed, Is.EqualTo(42));
        Assert.That(viewModel.Scene!.Fills.Count(fill => !fill.IsCorridor), Is.EqualTo(viewModel.Document.Rooms.Count));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.CanUndo, Is.False);
        Assert.That(viewModel.CanSave, Is.True);
        Assert.That(viewModel.ProjectText, Does.Contain("Unsaved changes"));
    }

    [Test]
    public async Task CryptProfile_GeneratesSavesReopensAndRegeneratesWithExactProvenance()
    {
        using var temp = new TempDirectory();
        var path = Path.Combine(temp.Path, "crypt-seed-42.dungeon.json");
        var picker = new FakePicker { SavePath = path };
        var prompt = new FakePrompt { Choice = ReplaceProjectChoice.Discard };
        var viewModel = TestSupport.CreateViewModel(picker, prompt);

        Assert.That(viewModel.GenerationProfile, Is.EqualTo(DungeonGenerationProfile.Branching));
        viewModel.GenerationProfile = DungeonGenerationProfile.Crypt;
        viewModel.Seed = "42";
        await viewModel.GenerateAsync();

        Assert.That(viewModel.HasDocument, Is.True, viewModel.StatusText);
        Assert.That(viewModel.Document!.Origin.GeneratorId, Is.EqualTo(CryptDungeonGenerator.GeneratorId));
        Assert.That(viewModel.Document.Origin.RulesRevision, Is.EqualTo(CryptDungeonGenerator.ProfileRulesRevision));
        Assert.That(viewModel.Document.Rooms.Single(room => room.ContentSnapshot.Tags.Contains("crypt/tomb")).DisplayLabel,
            Is.EqualTo("Burial Chamber"));
        Assert.That(viewModel.CanRegenerate, Is.True);
        Assert.That(viewModel.Scene!.Fills.Count(fill => !fill.IsCorridor), Is.EqualTo(viewModel.Document.Rooms.Count));

        await viewModel.SaveAsync(saveAs: true);
        Assert.That(viewModel.IsDirty, Is.False, viewModel.StatusText);
        var savedBytes = await File.ReadAllBytesAsync(path);
        var reopened = TestSupport.CreateViewModel(prompt: prompt);
        await reopened.OpenPathAsync(path);
        Assert.That(reopened.GenerationProfile, Is.EqualTo(DungeonGenerationProfile.Crypt));
        Assert.That(reopened.CanRegenerate, Is.True, reopened.StatusText);
        Assert.That(reopened.IsDirty, Is.False);

        await reopened.RegenerateAsync();
        Assert.That(reopened.GenerationProfile, Is.EqualTo(DungeonGenerationProfile.Crypt));
        Assert.That(reopened.Document!.Origin.RequestDigest, Is.EqualTo(viewModel.Document.Origin.RequestDigest));
        Assert.That(reopened.Document.Origin.GenerationResultDigest, Is.EqualTo(viewModel.Document.Origin.GenerationResultDigest));
        Assert.That(reopened.IsDirty, Is.False, reopened.StatusText);
        Assert.That(await File.ReadAllBytesAsync(path), Is.EqualTo(savedBytes));
    }

    [Test]
    public async Task LabelCommands_TrackSelectionUndoRedoAndCleanBaseline()
    {
        using var temp = new TempDirectory();
        var picker = new FakePicker { SavePath = Path.Combine(temp.Path, "unit.dungeon.json") };
        var viewModel = TestSupport.CreateViewModel(picker);
        await viewModel.GenerateAsync();
        await viewModel.SaveAsync(saveAs: true);

        var room = viewModel.Document!.Rooms[0];
        var originalLabel = room.DisplayLabel;
        Assert.That(viewModel.IsDirty, Is.False, viewModel.StatusText);
        Assert.That(viewModel.CanEditLabel, Is.False);
        Assert.That(viewModel.ApplyLabelCommand.CanExecute(null), Is.False);

        viewModel.SelectRoom(room.Id);
        Assert.That(viewModel.CanEditLabel, Is.True);
        viewModel.LabelText = "The Lantern Chamber";
        viewModel.ApplyLabelCommand.Execute(null);
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo("The Lantern Chamber"));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.CanUndo, Is.True);

        viewModel.Undo();
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo(originalLabel));
        Assert.That(viewModel.IsDirty, Is.False);
        Assert.That(viewModel.CanRedo, Is.True);

        viewModel.Redo();
        Assert.That(viewModel.Document!.Rooms.Single(item => item.Id == room.Id).DisplayLabel, Is.EqualTo("The Lantern Chamber"));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.CanUndo, Is.True);
    }

    [Test]
    public async Task WindowTitleTracksFileNameDirtyStateAndDocumentTransitions()
    {
        using var temp = new TempDirectory();
        var firstPath = Path.Combine(temp.Path, "Ancient Temple.dungeon.json");
        var secondPath = Path.Combine(temp.Path, "Moonlit Vault.dungeon.json");
        var picker = new FakePicker { SavePath = firstPath };
        var viewModel = TestSupport.CreateViewModel(picker, new FakePrompt
        {
            Choice = ReplaceProjectChoice.Discard
        });

        Assert.That(viewModel.WindowTitle, Is.EqualTo("Dungeon Studio"));
        await viewModel.GenerateAsync();
        Assert.That(viewModel.WindowTitle, Is.EqualTo("Dungeon Studio — Untitled *"));
        await viewModel.SaveAsync(saveAs: true);
        Assert.That(viewModel.WindowTitle, Is.EqualTo("Dungeon Studio — Ancient Temple.dungeon"));

        var room = viewModel.Document!.Rooms[0];
        viewModel.SelectRoom(room.Id);
        viewModel.LabelText = "Changed room";
        viewModel.ApplyLabel();
        Assert.That(viewModel.WindowTitle, Is.EqualTo("Dungeon Studio — Ancient Temple.dungeon *"));
        viewModel.Undo();
        Assert.That(viewModel.WindowTitle, Is.EqualTo("Dungeon Studio — Ancient Temple.dungeon"));
        viewModel.Redo();
        Assert.That(viewModel.WindowTitle, Is.EqualTo("Dungeon Studio — Ancient Temple.dungeon *"));

        picker.SavePath = secondPath;
        await viewModel.SaveAsync(saveAs: true);
        Assert.That(viewModel.WindowTitle, Is.EqualTo("Dungeon Studio — Moonlit Vault.dungeon"));
        Assert.That(viewModel.IsDirty, Is.False);

        var invalidPath = Path.Combine(temp.Path, "invalid.dungeon.json");
        await File.WriteAllTextAsync(invalidPath, "{\"schemaVersion\":999}");
        var current = viewModel.Document;
        await viewModel.OpenPathAsync(invalidPath);
        Assert.That(viewModel.Document, Is.SameAs(current));
        Assert.That(viewModel.WindowTitle, Is.EqualTo("Dungeon Studio — Moonlit Vault.dungeon"));

        var reopened = TestSupport.CreateViewModel();
        await reopened.OpenPathAsync(secondPath);
        Assert.That(reopened.WindowTitle, Is.EqualTo("Dungeon Studio — Moonlit Vault.dungeon"));
        await viewModel.NewBlankAsync();
        Assert.That(viewModel.WindowTitle, Is.EqualTo("Dungeon Studio — Untitled *"));
    }

    [Test]
    public async Task SaveAsCancellationAndWriteFailure_DoNotClearDirtyState()
    {
        using var temp = new TempDirectory();
        var picker = new FakePicker();
        var viewModel = TestSupport.CreateViewModel(picker);
        await viewModel.GenerateAsync();

        await viewModel.SaveAsync(saveAs: true);
        Assert.That(picker.SaveCalls, Is.EqualTo(1));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.ProjectPath, Is.Null);

        var blockedDestination = Path.Combine(temp.Path, "blocked.dungeon.json");
        Directory.CreateDirectory(blockedDestination);
        picker.SavePath = blockedDestination;
        await viewModel.SaveAsync(saveAs: true);

        Assert.That(picker.SaveCalls, Is.EqualTo(2));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.ProjectPath, Is.Null);
        Assert.That(viewModel.StatusIsError, Is.True);
    }

    [Test]
    public async Task InvalidAndFailedLoads_KeepTheCurrentDocumentUnchanged()
    {
        using var temp = new TempDirectory();
        var viewModel = TestSupport.CreateViewModel();
        await viewModel.GenerateAsync();
        var original = viewModel.Document!;
        var missing = Path.Combine(temp.Path, "missing.dungeon.json");

        await viewModel.OpenPathAsync(missing);
        Assert.That(viewModel.Document, Is.SameAs(original));
        Assert.That(viewModel.StatusIsError, Is.True);

        var invalid = Path.Combine(temp.Path, "invalid.dungeon.json");
        await File.WriteAllTextAsync(invalid, "{\"schemaVersion\":999}");
        await viewModel.OpenPathAsync(invalid);

        Assert.That(viewModel.Document, Is.SameAs(original));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.StatusIsError, Is.True);
    }

    [Test]
    public async Task UnsavedPromptCancelPreservesWork_AndDiscardAllowsOpen()
    {
        using var temp = new TempDirectory();
        var picker = new FakePicker();
        var prompt = new FakePrompt { Choice = ReplaceProjectChoice.Cancel };
        var viewModel = TestSupport.CreateViewModel(picker, prompt);
        await viewModel.GenerateAsync();
        var current = viewModel.Document;
        picker.OpenPath = WriteGeneratedProject(temp.Path, 9);

        await viewModel.OpenAsync();

        Assert.That(prompt.Calls, Is.EqualTo(1));
        Assert.That(picker.OpenCalls, Is.Zero);
        Assert.That(viewModel.Document, Is.SameAs(current));
        Assert.That(viewModel.IsDirty, Is.True);

        prompt.Choice = ReplaceProjectChoice.Discard;
        await viewModel.OpenAsync();

        Assert.That(picker.OpenCalls, Is.EqualTo(1));
        Assert.That(viewModel.Document!.Origin.Seed, Is.EqualTo(9));
        Assert.That(viewModel.IsDirty, Is.False);
    }

    [Test]
    public async Task MissingRecentProject_DoesNotDiscardUnsavedWorkOrPromptForIt()
    {
        using var temp = new TempDirectory();
        var prompt = new FakePrompt { Choice = ReplaceProjectChoice.Discard };
        var viewModel = TestSupport.CreateViewModel(prompt: prompt, recentProjectsStore: new FakeRecentProjectsStore());
        await viewModel.GenerateAsync();
        viewModel.SelectRoom(viewModel.Document!.Rooms[0].Id);
        viewModel.LabelText = "Keep this work";
        viewModel.ApplyLabel();
        var pending = viewModel.Document;

        await viewModel.OpenRecentPathAsync(Path.Combine(temp.Path, "removed-project.dungeon.json"));

        Assert.That(prompt.Calls, Is.Zero, "A stale recent entry should be checked before asking to discard changes.");
        Assert.That(viewModel.Document, Is.SameAs(pending));
        Assert.That(viewModel.IsDirty, Is.True);
        Assert.That(viewModel.StatusText, Does.Contain("no longer available"));
    }

    [Test]
    public async Task MissingContentPack_AllowsOpeningAndEditingButDisablesGeneration()
    {
        using var temp = new TempDirectory();
        var path = WriteGeneratedProject(temp.Path, 42);
        var viewModel = new StudioViewModel(null, new FakePicker(), new FakePrompt(), packLoadError: "Missing payload for test.",
            recentProjectsStore: new FakeRecentProjectsStore());
        Assert.That(viewModel.StatusText, Does.Contain("Missing payload for test."));

        await viewModel.OpenPathAsync(path);

        Assert.That(viewModel.HasDocument, Is.True);
        Assert.That(viewModel.CanGenerate, Is.False);
        Assert.That(viewModel.GenerateCommand.CanExecute(null), Is.False);
        Assert.That(viewModel.CanRegenerate, Is.False);
        Assert.That(viewModel.IsDirty, Is.False);
        var room = viewModel.Document!.Rooms[0];
        viewModel.SelectRoom(room.Id);
        viewModel.LabelText = "Editable without pack";
        viewModel.ApplyLabel();
        Assert.That(viewModel.Document!.Rooms[0].DisplayLabel, Is.EqualTo("Editable without pack"));
        Assert.That(viewModel.IsDirty, Is.True);
    }

    internal static string WriteGeneratedProject(string directory, long seed)
    {
        var pack = TestSupport.LoadPack();
        var codec = new ProjectJsonCodec();
        var projects = new StudioProjectService(codec);
        var generated = projects.Generate(seed, pack);
        Assert.That(generated.Success, Is.True, string.Join(Environment.NewLine, generated.Diagnostics));
        var path = Path.Combine(directory, seed.ToString(System.Globalization.CultureInfo.InvariantCulture) + ".dungeon.json");
        File.WriteAllBytes(path, codec.WriteCanonical(generated.Value!));
        return path;
    }
}
