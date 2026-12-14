using Avalonia.Controls;
using Avalonia.Platform.Storage;

namespace Dungeon.Studio;

internal sealed class AvaloniaProjectFilePicker : IProjectFilePicker
{
    private readonly Window _owner;

    public AvaloniaProjectFilePicker(Window owner) => _owner = owner;

    public async Task<string?> PickOpenPathAsync()
    {
        var files = await _owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions
        {
            Title = "Open Dungeon Studio project",
            AllowMultiple = false,
            FileTypeFilter = new[] { ProjectFileType() }
        });
        if (files.Count == 0) return null;
        if (!files[0].Path.IsFile) throw new InvalidDataException("Selected item is not a local project file.");
        return files[0].Path.LocalPath;
    }

    public async Task<string?> PickSavePathAsync(string suggestedFileName)
    {
        var selected = await _owner.StorageProvider.SaveFilePickerAsync(new FilePickerSaveOptions
        {
            Title = "Save Dungeon Studio project",
            SuggestedFileName = suggestedFileName,
            DefaultExtension = "dungeon.json",
            FileTypeChoices = new[] { ProjectFileType() }
        });
        if (selected == null) return null;
        if (!selected.Path.IsFile) throw new InvalidDataException("Selected destination is not a local file.");
        return selected.Path.LocalPath;
    }

    private static FilePickerFileType ProjectFileType() =>
        new("Dungeon Studio Project") { Patterns = new[] { "*.dungeon.json" } };
}

internal sealed class AvaloniaEditorActionPrompt : IEditorActionPrompt
{
    private readonly Window _owner;
    public AvaloniaEditorActionPrompt(Window owner) => _owner = owner;

    public async Task<bool> ConfirmDeleteRoomAsync(string roomLabel, int incidentConnectionCount)
    {
        var dialog = CreateDeleteRoomDialog(roomLabel, incidentConnectionCount);
        return await dialog.ShowForAsync(_owner);
    }

    internal static KeyboardChoiceDialog<bool> CreateDeleteRoomDialog(string roomLabel, int incidentConnectionCount) =>
        new("Delete room",
            "Delete " + roomLabel + "? This also removes " + incidentConnectionCount
                + " connected passage(s), their corridors and doors. Any required entrance or exit replacement is applied in the same edit.",
            new[] { ("Cancel", false), ("Delete room", true) }, cancelIndex: 0, initialIndex: 0);
}

internal sealed class AvaloniaUnsavedChangesPrompt : IUnsavedChangesPrompt
{
    private readonly Window _owner;

    public AvaloniaUnsavedChangesPrompt(Window owner) => _owner = owner;

    public async Task<ReplaceProjectChoice> ConfirmReplaceAsync()
    {
        var dialog = CreateUnsavedChangesDialog();
        return await dialog.ShowForAsync(_owner) ?? ReplaceProjectChoice.Cancel;
    }

    internal static KeyboardChoiceDialog<ReplaceProjectChoice?> CreateUnsavedChangesDialog(int initialIndex = 2) =>
        new("Unsaved project",
            "This project has unsaved changes. Save them before replacing it?",
            new[]
            {
                ("Save", (ReplaceProjectChoice?)ReplaceProjectChoice.Save),
                ("Discard", ReplaceProjectChoice.Discard),
                ("Cancel", ReplaceProjectChoice.Cancel)
            },
            cancelIndex: 2, initialIndex: initialIndex);
}
