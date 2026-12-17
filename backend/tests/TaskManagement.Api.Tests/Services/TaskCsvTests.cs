using System.Text;
using TaskManagement.Api.Exceptions;
using TaskManagement.Api.Services;

namespace TaskManagement.Api.Tests.Services;

public class TaskCsvTests
{
    private static Task<IReadOnlyList<TaskCsvRow>> ReadAsync(string text) =>
        TaskCsv.ReadAsync(new MemoryStream(Encoding.UTF8.GetBytes(text)));

    [Fact]
    public async Task WrittenFile_ReadsBackTheSame()
    {
        var row = new TaskCsvRow("Say \"hi\", then go", "Line one\nLine two", "High", "Pending", "2027-01-11", "Work", "Zoë Lee");

        var bytes = await TaskCsv.WriteAsync([row]);

        Assert.Equal(Encoding.UTF8.GetPreamble(), bytes[..3]);
        Assert.Equal(row, Assert.Single(await TaskCsv.ReadAsync(new MemoryStream(bytes))));
    }

    [Theory]
    [InlineData("=1+1")]
    [InlineData("+92 300")]
    [InlineData("-5 percent")]
    [InlineData("@team")]
    public async Task FormulaLikeText_IsWrittenAsPlainTextAndRestored(string title)
    {
        var bytes = await TaskCsv.WriteAsync([new TaskCsvRow(title, "", "", "", "", "", "")]);

        Assert.Contains($"'{title}", Encoding.UTF8.GetString(bytes));
        Assert.Equal(title, Assert.Single(await TaskCsv.ReadAsync(new MemoryStream(bytes))).Title);
    }

    [Fact]
    public async Task Read_AcceptsAnyColumnOrderAndMissingOptionalColumns()
    {
        var rows = await ReadAsync("priority, TITLE \r\nLow,First\r\n\r\nHigh,Second\r\n");

        Assert.Equal(["First", "Second"], rows.Select(r => r.Title));
        Assert.Equal("Low", rows[0].Priority);
        Assert.Equal("", rows[0].Description);
    }

    [Fact]
    public async Task Read_ShortRow_LeavesTheRestEmpty()
    {
        var row = Assert.Single(await ReadAsync("Title,Priority\nOnly a title\n"));

        Assert.Equal(("Only a title", ""), (row.Title, row.Priority));
    }

    [Theory]
    [InlineData("")]
    [InlineData("Name,Priority\nTask,Low\n")]
    [InlineData("Title\nbad\"quote\n")]
    [InlineData("Title\n\"never closed\n")]
    public async Task Read_UnusableFile_ThrowsBadRequest(string text)
    {
        await Assert.ThrowsAsync<BadRequestException>(() => ReadAsync(text));
    }

    [Fact]
    public async Task Read_TooManyRows_ThrowsBadRequest()
    {
        var text = "Title\n" + string.Concat(Enumerable.Repeat("Task\n", TaskCsv.MaxRows + 1));

        await Assert.ThrowsAsync<BadRequestException>(() => ReadAsync(text));
    }
}
