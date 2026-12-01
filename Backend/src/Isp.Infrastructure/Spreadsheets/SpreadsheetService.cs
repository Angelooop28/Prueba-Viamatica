using System.Globalization;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;
using Isp.Application.Common.Interfaces;
using Isp.Domain.Exceptions;

namespace Isp.Infrastructure.Spreadsheets;

public sealed class SpreadsheetService : ISpreadsheetService
{
    public IReadOnlyList<SpreadsheetRow> Read(Stream stream, string fileName)
    {
        var ext = Path.GetExtension(fileName).ToLowerInvariant();
        return ext switch
        {
            ".xlsx" => ReadXlsx(stream),
            ".csv" => ReadCsv(stream),
            _ => throw new BusinessRuleException("Formato de archivo no soportado. Use .xlsx o .csv.")
        };
    }

    public byte[] BuildTemplate(IReadOnlyList<string> headers, IReadOnlyList<IReadOnlyList<string>> sampleRows)
    {
        using var workbook = new XLWorkbook();
        var sheet = workbook.Worksheets.Add("Plantilla");

        for (var c = 0; c < headers.Count; c++)
        {
            var cell = sheet.Cell(1, c + 1);
            cell.Value = headers[c];
            cell.Style.Font.Bold = true;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
        }

        for (var r = 0; r < sampleRows.Count; r++)
        {
            var row = sampleRows[r];
            for (var c = 0; c < row.Count; c++)
            {
                var cell = sheet.Cell(r + 2, c + 1);
                cell.Style.NumberFormat.Format = "@";
                cell.SetValue(row[c]);
            }
        }

        sheet.Columns().AdjustToContents();

        using var ms = new MemoryStream();
        workbook.SaveAs(ms);
        return ms.ToArray();
    }

    private static IReadOnlyList<SpreadsheetRow> ReadXlsx(Stream stream)
    {
        using var workbook = new XLWorkbook(stream);
        var sheet = workbook.Worksheets.FirstOrDefault()
            ?? throw new BusinessRuleException("El archivo Excel no contiene hojas.");

        var usedRange = sheet.RangeUsed();
        if (usedRange is null)
        {
            return [];
        }

        var firstRow = usedRange.FirstRow();
        var headers = new Dictionary<int, string>();
        foreach (var cell in firstRow.CellsUsed())
        {
            var key = SpreadsheetRow.NormalizeHeaderKey(cell.GetString());
            if (!string.IsNullOrEmpty(key))
            {
                headers[cell.Address.ColumnNumber] = key;
            }
        }

        var result = new List<SpreadsheetRow>();
        foreach (var row in usedRange.RowsUsed().Skip(1))
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (var (colIndex, header) in headers)
            {
                dict[header] = ReadCellText(row.Cell(colIndex));
            }

            if (dict.Values.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            result.Add(new SpreadsheetRow(row.RowNumber(), dict));
        }

        return result;
    }

    // Preserves plain integer digits when Excel stores 13-digit RUCs or phones as numeric cells instead of text.
    private static string ReadCellText(IXLCell cell)
    {
        if (cell.DataType == XLDataType.Number)
        {
            var number = cell.GetDouble();
            if (Math.Abs(number % 1) < double.Epsilon)
            {
                return Convert.ToDecimal(number).ToString("0", CultureInfo.InvariantCulture);
            }
        }

        return cell.GetFormattedString().Trim();
    }

    private static IReadOnlyList<SpreadsheetRow> ReadCsv(Stream stream)
    {
        using var reader = new StreamReader(stream, leaveOpen: true);
        var content = reader.ReadToEnd();
        if (string.IsNullOrWhiteSpace(content))
        {
            return [];
        }

        var firstLine = content.Split('\n', 2)[0];
        var delimiter = firstLine.Count(c => c == ';') > firstLine.Count(c => c == ',') ? ";" : ",";

        var config = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            Delimiter = delimiter,
            HasHeaderRecord = true,
            MissingFieldFound = null,
            HeaderValidated = null,
            BadDataFound = null,
            TrimOptions = TrimOptions.Trim
        };

        using var stringReader = new StringReader(content);
        using var csv = new CsvReader(stringReader, config);
        if (!csv.Read() || !csv.ReadHeader() || csv.HeaderRecord is null)
        {
            return [];
        }

        var headers = csv.HeaderRecord.Select(SpreadsheetRow.NormalizeHeaderKey).ToArray();
        var result = new List<SpreadsheetRow>();
        var rowNumber = 1;

        while (csv.Read())
        {
            rowNumber++;
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            for (var i = 0; i < headers.Length; i++)
            {
                dict[headers[i]] = csv.TryGetField<string>(i, out var val) && val is not null ? val.Trim() : string.Empty;
            }

            if (dict.Values.All(string.IsNullOrWhiteSpace))
            {
                continue;
            }

            result.Add(new SpreadsheetRow(rowNumber, dict));
        }

        return result;
    }
}
