namespace CampusCanteen.Api.Features.DailyMenus.UpdateDailyMenu;

// Entries este nullable doar pentru ca JSON-ul poate omite campul; handlerul
// raspunde cu eroare de validare pe campul "entries", ca inainte de refactorizare.
public sealed record UpdateDailyMenuCommand(
    Guid Id,
    DateOnly Date,
    TimeOnly OrderCutoff,
    IReadOnlyList<UpdateDailyMenuEntryCommand>? Entries
);
