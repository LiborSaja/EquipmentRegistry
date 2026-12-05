using EquipmentRegistry.DataAccess.Entities;

namespace EquipmentRegistry.DataAccess.Interfaces;

/// <summary>
/// An equipment record together with the name of its category, as returned by a search. The list is
/// sorted and shown by the category name, so it belongs to the row (in a database it comes from a join).
/// </summary>
/// <param name="Equipment">The record.</param>
/// <param name="CategoryName">Displayed name of the record's category; empty when the category does not exist.</param>
public sealed record EquipmentRow(Equipment Equipment, string CategoryName);
