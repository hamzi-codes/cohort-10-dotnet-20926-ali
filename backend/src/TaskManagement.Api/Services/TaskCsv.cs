using System.Globalization;
using System.Text;
using CsvHelper;
using CsvHelper.Configuration;

namespace TaskManagement.Api.Services;

/// <summary>One task as it appears in a CSV file.</summary>
public record TaskCsvRow(
    string Title,
    string Description,
    string Priority,
    string Status,
    string DueDate,
    string Category,
    string Assignee);

/// <summary>Reads and writes the task CSV format.</summary>
public static class TaskCsv
{
    public const int MaxRows = 500;
    public const string DateFormat = "yyyy-MM-dd";

    private static readonly string[] Columns =
        ["Title", "Description", "Priority", "Status", "DueDate", "Category", "Assignee"];

    // A spreadsheet would run a cell starting with one of these as a formula.
    private const string FormulaStarts = "=+-@\t\r";

    public static async Task<byte[]> WriteAsync(IEnumerable<TaskCsvRow> rows)
    {
        ArgumentNullException.ThrowIfNull(rows);

        await using var text = new StringWriter(CultureInfo.InvariantCulture);
        await using (var csv = new CsvWriter(text, CultureInfo.InvariantCulture))
        {
            foreach (var column in Columns)
            {
                csv.WriteField(column);
            }

            await csv.NextRecordAsync();
            foreach (var row in rows)
            {
                foreach (var value in new[] { row.Title, row.Description, row.Priority, row.Status, row.DueDate, row.Category, row.Assignee })
                {
                    csv.WriteField(Protect(value));
                }

                await csv.NextRecordAsync();
            }
        }

        // The byte order mark makes Excel read the file as UTF-8.
        return [.. Encoding.UTF8.GetPreamble(), .. Encoding.UTF8.GetBytes(text.ToString())];
    }

    /// <summary>Reads the data rows. A missing optional column counts as empty.</summary>
    /// <exception cref="Exceptions.BadRequestException">The file is not a usable task CSV.</exception>
    public static async Task<IReadOnlyList<TaskCsvRow>> ReadAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);

        var configuration = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            PrepareHeaderForMatch = args => args.Header.Trim().ToUpperInvariant()
        };
        using var reader = new StreamReader(stream);
        using var csv = new CsvReader(reader, configuration);
        var rows = new List<TaskCsvRow>();

        try
        {
            if (!await csv.ReadAsync() || !csv.ReadHeader() || !HasTitleColumn(csv))
            {
                throw new Exceptions.BadRequestException("The file needs a header row with a Title column.");
            }

            while (await csv.ReadAsync())
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (rows.Count == MaxRows)
                {
                    throw new Exceptions.BadRequestException($"A file can hold at most {MaxRows} tasks.");
                }

                string Field(string name) =>
                    csv.TryGetField<string>(name.ToUpperInvariant(), out var value) ? Restore(value ?? "").Trim() : "";

                rows.Add(new TaskCsvRow(
                    Field("Title"), Field("Description"), Field("Priority"), Field("Status"),
                    Field("DueDate"), Field("Category"), Field("Assignee")));
            }
        }
        catch (CsvHelperException)
        {
            throw new Exceptions.BadRequestException("The file is not valid CSV.");
        }

        return rows;
    }

    private static bool HasTitleColumn(CsvReader csv) =>
        csv.HeaderRecord?.Any(h => h.Trim().Equals("Title", StringComparison.OrdinalIgnoreCase)) == true;

    private static string Protect(string value) =>
        value.Length > 0 && FormulaStarts.Contains(value[0]) ? $"'{value}" : value;

    private static string Restore(string value) =>
        value.Length > 1 && value[0] == '\'' && FormulaStarts.Contains(value[1]) ? value[1..] : value;
}
