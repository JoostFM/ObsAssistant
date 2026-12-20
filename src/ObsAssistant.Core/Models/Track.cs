namespace ObsAssistant.Core.Models;

public record Track(
    string Artist,
    string Title,
    int? Ranking = null,
    string? AdditionalInfo = null
);
