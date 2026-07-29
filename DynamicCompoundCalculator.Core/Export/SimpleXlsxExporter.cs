using System.Globalization;
using System.IO.Compression;
using System.Text;
using System.Xml;
using DynamicCompoundCalculator.Models;

namespace DynamicCompoundCalculator.Export;

/// <summary>不依赖 Office 的轻量 Open XML 导出器，适合 Android 设备。</summary>
public sealed class SimpleXlsxExporter
{
    public async Task ExportAsync(SimulationResult result, string filePath, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentException.ThrowIfNullOrWhiteSpace(filePath);
        var directory = Path.GetDirectoryName(filePath);
        if (!string.IsNullOrEmpty(directory)) Directory.CreateDirectory(directory);

        await using var stream = new FileStream(filePath, FileMode.Create, FileAccess.ReadWrite, FileShare.None, 64 * 1024, true);
        using var archive = new ZipArchive(stream, ZipArchiveMode.Create, leaveOpen: true, Encoding.UTF8);
        WriteText(archive, "[Content_Types].xml", ContentTypes);
        WriteText(archive, "_rels/.rels", RootRelationships);
        WriteText(archive, "xl/workbook.xml", Workbook);
        WriteText(archive, "xl/_rels/workbook.xml.rels", WorkbookRelationships);
        WriteText(archive, "xl/styles.xml", Styles);
        WriteSummary(archive, result.Summary);
        WriteDetails(archive, result.DailyResults, cancellationToken);
        await stream.FlushAsync(cancellationToken);
    }

    private static void WriteSummary(ZipArchive archive, SimulationSummary summary)
    {
        var rows = new (string Label, object Value, bool Percent)[]
        {
            ("初始本金", summary.InitialPrincipal, false), ("最终余额", summary.FinalBalance, false),
            ("总收益", summary.TotalProfit, false), ("总收益率", summary.TotalReturnRate, true),
            ("累计追加本金", summary.TotalContributions, false), ("累计取出本金", summary.TotalWithdrawals, false),
            ("实际投入本金", summary.ActualInvestedPrincipal, false), ("计算天数", summary.CalculationDays, false),
            ("平均每日收益", summary.AverageDailyProfit, false), ("最大单日收益", summary.MaximumDailyProfit, false),
            ("最大单日亏损", summary.MaximumDailyLoss, false), ("最大回撤", summary.MaximumDrawdown, true)
        };

        using var writer = CreateSheetWriter(archive, "xl/worksheets/sheet1.xml");
        StartSheet(writer);
        WriteRow(writer, 1, StringCell("A1", "动态复利计算统计"), StringCell("B1", DateTime.Now.ToString("yyyy-MM-dd HH:mm")));
        var index = 3;
        foreach (var row in rows)
        {
            var value = Convert.ToDecimal(row.Value, CultureInfo.InvariantCulture);
            WriteRow(writer, index, StringCell($"A{index}", row.Label), NumberCell($"B{index}", value, row.Percent ? 2 : 1));
            index++;
        }
        WriteRow(writer, index + 1, StringCell($"A{index + 1}", "自动总结"));
        WriteRow(writer, index + 2, StringCell($"A{index + 2}", summary.TextSummary));
        EndSheet(writer);
    }

    private static void WriteDetails(ZipArchive archive, IEnumerable<DailyResult> results, CancellationToken cancellationToken)
    {
        var headers = new[] { "日期", "开始余额", "追加金额", "取出金额", "阶段", "利率类型", "使用利率", "当日收益", "手续费", "税费", "特殊调整", "净收益", "结束余额", "累计投入", "累计取出", "实际投入", "累计收益", "回撤", "暂停收益", "当天事件" };
        using var writer = CreateSheetWriter(archive, "xl/worksheets/sheet2.xml");
        StartSheet(writer);
        WriteRow(writer, 1, headers.Select((header, i) => StringCell(CellReference(i + 1, 1), header)).ToArray());
        var rowIndex = 2;
        foreach (var item in results.OrderBy(x => x.Date))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var cells = new[]
            {
                StringCell($"A{rowIndex}", item.Date.ToString("yyyy-MM-dd")),
                NumberCell($"B{rowIndex}", item.StartingBalance), NumberCell($"C{rowIndex}", item.DepositAmount),
                NumberCell($"D{rowIndex}", item.WithdrawalAmount), StringCell($"E{rowIndex}", item.ActiveRateStageName ?? ""),
                StringCell($"F{rowIndex}", RateTypeText(item.AppliedRateType)), NumberCell($"G{rowIndex}", item.AppliedRateValue ?? 0m, 3),
                NumberCell($"H{rowIndex}", item.GrossEarnings), NumberCell($"I{rowIndex}", item.Fee), NumberCell($"J{rowIndex}", item.Tax),
                NumberCell($"K{rowIndex}", item.SpecialAdjustment), NumberCell($"L{rowIndex}", item.NetEarnings),
                NumberCell($"M{rowIndex}", item.EndingBalance), NumberCell($"N{rowIndex}", item.CumulativeContributions),
                NumberCell($"O{rowIndex}", item.CumulativeWithdrawals), NumberCell($"P{rowIndex}", item.ActualInvestedPrincipal),
                NumberCell($"Q{rowIndex}", item.CumulativeProfit), NumberCell($"R{rowIndex}", item.DrawdownRate, 2),
                StringCell($"S{rowIndex}", item.EarningsPaused ? "是" : "否"), StringCell($"T{rowIndex}", item.EventsSummary)
            };
            WriteRow(writer, rowIndex++, cells);
        }
        EndSheet(writer);
    }

    private static XmlWriter CreateSheetWriter(ZipArchive archive, string path)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        return XmlWriter.Create(entry.Open(), new XmlWriterSettings { Encoding = new UTF8Encoding(false), Indent = false, CloseOutput = true });
    }

    private static void StartSheet(XmlWriter writer)
    {
        writer.WriteStartDocument();
        writer.WriteStartElement("worksheet", "http://schemas.openxmlformats.org/spreadsheetml/2006/main");
        writer.WriteStartElement("sheetData");
    }

    private static void EndSheet(XmlWriter writer)
    {
        writer.WriteEndElement(); writer.WriteEndElement(); writer.WriteEndDocument();
    }

    private static void WriteRow(XmlWriter writer, int index, params Action<XmlWriter>[] cells)
    {
        writer.WriteStartElement("row"); writer.WriteAttributeString("r", index.ToString(CultureInfo.InvariantCulture));
        foreach (var cell in cells) cell(writer);
        writer.WriteEndElement();
    }

    private static Action<XmlWriter> StringCell(string reference, string value) => writer =>
    {
        writer.WriteStartElement("c"); writer.WriteAttributeString("r", reference); writer.WriteAttributeString("t", "inlineStr");
        writer.WriteStartElement("is"); writer.WriteElementString("t", value ?? string.Empty); writer.WriteEndElement(); writer.WriteEndElement();
    };

    private static Action<XmlWriter> NumberCell(string reference, decimal value, int style = 1) => writer =>
    {
        writer.WriteStartElement("c"); writer.WriteAttributeString("r", reference); writer.WriteAttributeString("s", style.ToString(CultureInfo.InvariantCulture));
        writer.WriteElementString("v", value.ToString(CultureInfo.InvariantCulture)); writer.WriteEndElement();
    };

    private static string CellReference(int column, int row)
    {
        var name = string.Empty;
        while (column > 0) { column--; name = (char)('A' + column % 26) + name; column /= 26; }
        return name + row.ToString(CultureInfo.InvariantCulture);
    }

    private static void WriteText(ZipArchive archive, string path, string content)
    {
        var entry = archive.CreateEntry(path, CompressionLevel.Optimal);
        using var writer = new StreamWriter(entry.Open(), new UTF8Encoding(false));
        writer.Write(content);
    }

    private static string RateTypeText(InterestRateType? type) => type switch
    {
        InterestRateType.DailyPercentage => "每日百分比", InterestRateType.WeeklyPercentage => "每周复利",
        InterestRateType.MonthlyPercentage => "每月复利", InterestRateType.AnnualPercentage => "每年复利",
        InterestRateType.EveryNDaysPercentage => "每N天复利", InterestRateType.FixedMultiplier => "固定倍数",
        InterestRateType.FixedAmount => "固定金额", _ => string.Empty
    };

    private const string ContentTypes = """<?xml version="1.0" encoding="UTF-8"?><Types xmlns="http://schemas.openxmlformats.org/package/2006/content-types"><Default Extension="rels" ContentType="application/vnd.openxmlformats-package.relationships+xml"/><Default Extension="xml" ContentType="application/xml"/><Override PartName="/xl/workbook.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.sheet.main+xml"/><Override PartName="/xl/worksheets/sheet1.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/worksheets/sheet2.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.worksheet+xml"/><Override PartName="/xl/styles.xml" ContentType="application/vnd.openxmlformats-officedocument.spreadsheetml.styles+xml"/></Types>""";
    private const string RootRelationships = """<?xml version="1.0" encoding="UTF-8"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/officeDocument" Target="xl/workbook.xml"/></Relationships>""";
    private const string Workbook = """<?xml version="1.0" encoding="UTF-8"?><workbook xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main" xmlns:r="http://schemas.openxmlformats.org/officeDocument/2006/relationships"><sheets><sheet name="统计结果" sheetId="1" r:id="rId1"/><sheet name="每日明细" sheetId="2" r:id="rId2"/></sheets></workbook>""";
    private const string WorkbookRelationships = """<?xml version="1.0" encoding="UTF-8"?><Relationships xmlns="http://schemas.openxmlformats.org/package/2006/relationships"><Relationship Id="rId1" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet1.xml"/><Relationship Id="rId2" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/worksheet" Target="worksheets/sheet2.xml"/><Relationship Id="rId3" Type="http://schemas.openxmlformats.org/officeDocument/2006/relationships/styles" Target="styles.xml"/></Relationships>""";
    private const string Styles = """<?xml version="1.0" encoding="UTF-8"?><styleSheet xmlns="http://schemas.openxmlformats.org/spreadsheetml/2006/main"><fonts count="1"><font><sz val="11"/><name val="Calibri"/></font></fonts><fills count="2"><fill><patternFill patternType="none"/></fill><fill><patternFill patternType="gray125"/></fill></fills><borders count="1"><border/></borders><cellStyleXfs count="1"><xf numFmtId="0" fontId="0" fillId="0" borderId="0"/></cellStyleXfs><cellXfs count="4"><xf numFmtId="0" fontId="0" fillId="0" borderId="0" xfId="0"/><xf numFmtId="4" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/><xf numFmtId="10" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/><xf numFmtId="2" fontId="0" fillId="0" borderId="0" xfId="0" applyNumberFormat="1"/></cellXfs></styleSheet>""";
}
