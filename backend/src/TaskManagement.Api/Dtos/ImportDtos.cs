namespace TaskManagement.Api.Dtos;

/// <summary>A CSV row that was skipped. Row 1 is the header.</summary>
public record ImportError(int Row, string Message);

public record ImportResult(int Imported, IReadOnlyList<ImportError> Errors);
