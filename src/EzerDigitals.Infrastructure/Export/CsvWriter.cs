using System.Globalization;
using System.Text;

namespace EzerDigitals.Infrastructure.Export;

/// <summary>
/// Minimal RFC 4180 CSV writer tuned for Excel:
/// <list type="bullet">
/// <item>UTF-8 with a byte-order mark, so ₹ and Indian names display correctly.</item>
/// <item>Fields containing commas, quotes or line breaks are quoted.</item>
/// <item>Text that starts with = + - @ is prefixed with an apostrophe, so a cell can never run as a formula (CSV injection).</item>
/// <item>Numbers are written without currency symbols or grouping, so Excel can add them up.</item>
/// </list>
/// </summary>
internal sealed class CsvWriter : IAsyncDisposable
{
    private static readonly UTF8Encoding Utf8WithBom = new(encoderShouldEmitUTF8Identifier: true);

    private readonly StreamWriter _writer;
    private bool _rowStarted;

    public CsvWriter(Stream stream)
    {
        _writer = new StreamWriter(stream, Utf8WithBom) { NewLine = "\r\n" };
    }

    public void WriteRow(params string?[] fields)
    {
        foreach (var field in fields)
        {
            WriteText(field);
        }

        EndRow();
    }

    public CsvWriter WriteText(string? value)
    {
        WriteRaw(Escape(Neutralise(value ?? string.Empty)));
        return this;
    }

    public CsvWriter WriteMoney(decimal value)
    {
        WriteRaw(value.ToString("0.00", CultureInfo.InvariantCulture));
        return this;
    }

    public CsvWriter WriteNumber(int value)
    {
        WriteRaw(value.ToString(CultureInfo.InvariantCulture));
        return this;
    }

    public CsvWriter WriteDate(DateTime value)
    {
        WriteRaw(value.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));
        return this;
    }

    public void EndRow()
    {
        _writer.WriteLine();
        _rowStarted = false;
    }

    public async ValueTask DisposeAsync()
    {
        await _writer.FlushAsync().ConfigureAwait(false);
        await _writer.DisposeAsync().ConfigureAwait(false);
    }

    internal static string Escape(string value) =>
        value.AsSpan().IndexOfAny(",\"\r\n") >= 0
            ? "\"" + value.Replace("\"", "\"\"", StringComparison.Ordinal) + "\""
            : value;

    internal static string Neutralise(string value) =>
        value.Length > 0 && value[0] is '=' or '+' or '-' or '@' or '\t' or '\r' ? "'" + value : value;

    private void WriteRaw(string value)
    {
        if (_rowStarted)
        {
            _writer.Write(',');
        }

        _writer.Write(value);
        _rowStarted = true;
    }
}
