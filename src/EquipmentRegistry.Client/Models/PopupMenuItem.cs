namespace EquipmentRegistry.Client.Models;

/// <summary>
/// One item of a <see cref="Components.PopupMenu"/>: a row action, or an option of a column filter.
/// </summary>
public class PopupMenuItem
{
    /// <summary>
    /// Text of the item.
    /// </summary>
    public required string Text { get; init; }

    /// <summary>
    /// Runs when the user chooses the item; the menu is already closed.
    /// </summary>
    public required Func<Task> OnSelect { get; init; }

    /// <summary>
    /// Null for a plain action; true or false for an option of a choice, where the selected option is ticked.
    /// </summary>
    public bool? IsChecked { get; init; }

    /// <summary>
    /// True when the item looks disabled. It still reacts to a click, so it can explain why the action
    /// is not possible (a real disabled button would not even show its tooltip).
    /// </summary>
    public bool LooksDisabled { get; init; }

    /// <summary>
    /// Tooltip of the item; null for none.
    /// </summary>
    public string? Title { get; init; }
}
