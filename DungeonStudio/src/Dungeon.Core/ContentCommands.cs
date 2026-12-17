namespace Dungeon.Core;

public sealed class EditRoomAuthoringCommand : EditorCommand
{
    public string RoomId { get; }
    public string Description { get; }
    public string Purpose { get; }
    public EditRoomAuthoringCommand(string roomId, string description, string purpose)
    { RoomId = roomId; Description = description; Purpose = purpose; }
}

public sealed class CreateAuthoredContentCommand : EditorCommand
{
    public AuthoredContent Item { get; }
    public CreateAuthoredContentCommand(AuthoredContent item) => Item = item;
}
public sealed class EditAuthoredContentCommand : EditorCommand
{
    public AuthoredContent Item { get; }
    public EditAuthoredContentCommand(AuthoredContent item) => Item = item;
}
public sealed class DeleteAuthoredContentCommand : EditorCommand
{
    public string Id { get; }
    public DeleteAuthoredContentCommand(string id) => Id = id;
}
public sealed class CreateDoorMechanismCommand : EditorCommand
{
    public DoorMechanism Item { get; }
    public CreateDoorMechanismCommand(DoorMechanism item) => Item = item;
}
public sealed class EditDoorMechanismDescriptionCommand : EditorCommand
{
    public DoorMechanism Item { get; }
    public EditDoorMechanismDescriptionCommand(DoorMechanism item) => Item = item;
}
public sealed class DeleteDoorMechanismCommand : EditorCommand
{
    public string Id { get; }
    public DeleteDoorMechanismCommand(string id) => Id = id;
}

internal static class ContentCommandApplier
{
    public static bool Handles(EditorCommand command) => command is EditRoomAuthoringCommand
        or CreateAuthoredContentCommand or EditAuthoredContentCommand or DeleteAuthoredContentCommand
        or CreateDoorMechanismCommand or EditDoorMechanismDescriptionCommand or DeleteDoorMechanismCommand;

    public static OperationResult<DungeonDocument> Apply(DungeonDocument document, EditorCommand command)
    {
        OperationResult<DungeonDocument> Fail(string message) =>
            OperationResult<DungeonDocument>.Fail(new Diagnostic("content.edit", "", message));
        var texts = document.RoomTexts.ToList();
        var items = document.AuthoredContents.ToList();
        var mechanisms = document.DoorMechanisms.ToList();
        bool ValidReference(ContentReference? reference) => reference == null || (reference.Kind switch
        {
            ContentReferenceKind.Door => document.Doors.Any(x => x.Id == reference.Id),
            ContentReferenceKind.Mechanism => mechanisms.Any(x => x.Id == reference.Id),
            _ => false
        });
        switch (command)
        {
            case EditRoomAuthoringCommand edit:
                if (!document.Rooms.Any(x => x.Id == edit.RoomId)) return Fail("Room does not exist.");
                var previous = texts.SingleOrDefault(x => x.RoomId == edit.RoomId);
                if ((previous?.Description ?? "") == edit.Description && (previous?.Purpose ?? "") == edit.Purpose)
                    return OperationResult<DungeonDocument>.Ok(document);
                texts.RemoveAll(x => x.RoomId == edit.RoomId);
                if (edit.Description.Length != 0 || edit.Purpose.Length != 0)
                    texts.Add(new RoomAuthoringText(edit.RoomId, edit.Description, edit.Purpose));
                break;
            case CreateAuthoredContentCommand create:
                if (!ValidReference(create.Item.Reference) || items.Any(x => x.Id == create.Item.Id))
                    return Fail("Content identity or reference is invalid.");
                items.Add(create.Item);
                break;
            case EditAuthoredContentCommand edit:
                var index = items.FindIndex(x => x.Id == edit.Item.Id);
                if (index < 0 || items[index].Kind != edit.Item.Kind ||
                    (items[index].Reference != edit.Item.Reference && !ValidReference(edit.Item.Reference)))
                    return Fail("Content or reference is invalid.");
                items[index] = edit.Item;
                break;
            case DeleteAuthoredContentCommand delete:
                if (items.Any(x => x.Owner.Kind == ContentOwnerKind.Container && x.Owner.Id == delete.Id))
                    return Fail("Move or remove the container's contents first.");
                if (items.RemoveAll(x => x.Id == delete.Id) != 1) return Fail("Content does not exist.");
                break;
            case CreateDoorMechanismCommand create:
                if (!document.Doors.Any(x => x.Id == create.Item.DoorId)) return Fail("Door does not exist.");
                mechanisms.Add(create.Item);
                break;
            case EditDoorMechanismDescriptionCommand edit:
                var mechanismIndex = mechanisms.FindIndex(x => x.Id == edit.Item.Id);
                if (mechanismIndex < 0 || mechanisms[mechanismIndex].DoorId != edit.Item.DoorId)
                    return Fail("Mechanism door binding cannot change.");
                mechanisms[mechanismIndex] = edit.Item;
                break;
            case DeleteDoorMechanismCommand delete:
                if (mechanisms.RemoveAll(x => x.Id == delete.Id) != 1) return Fail("Mechanism does not exist.");
                break;
        }
        var candidate = document.WithAuthoring(texts, items, mechanisms);
        var diagnostics = DungeonValidator.ValidateForAuthoring(candidate);
        return diagnostics.Count == 0 ? OperationResult<DungeonDocument>.Ok(candidate)
            : OperationResult<DungeonDocument>.Fail(diagnostics);
    }
}
