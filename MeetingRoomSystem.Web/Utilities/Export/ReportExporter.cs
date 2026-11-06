using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using QuestPDF.Fluent;
using QuestPDF.Helpers;
using QuestPDF.Infrastructure;

namespace MeetingRoomSystem.Web.Utilities.Export
{
    public static class ReportExporter
    {
        private const string PdfFont = "Arial";

        private const char CsvSeparator = ';';

        private static readonly CultureInfo CsvCulture = CultureInfo.InvariantCulture;

        private const string DateFormat = "dd.MM.yyyy";
        private const string DateTimeFormat = "dd.MM.yyyy HH:mm";

        static ReportExporter()
        {
            QuestPDF.Settings.License = LicenseType.Community;

            QuestPDF.Settings.UseSystemFonts = true;

            QuestPDF.Settings.ThrowOnMissingFontFamilies = false;
        }

        public static (byte[] Bytes, string ContentType, string Extension) Build(ReportTable table, string? format)
        {
            switch ((format ?? "xlsx").Trim().ToLowerInvariant())
            {
                case "csv":
                    return (ToCsv(table), "text/csv; charset=utf-8", "csv");
                case "pdf":
                    return (ToPdf(table), "application/pdf", "pdf");
                default:
                    return (ToExcel(table),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "xlsx");
            }
        }

        public static byte[] ToCsv(ReportTable t)
        {
            var sb = new StringBuilder();
            sb.AppendLine(string.Join(CsvSeparator, t.Columns.Select(c => CsvEscape(c.Header, false))));

            foreach (var row in t.Rows)
            {
                var cells = new string[t.Columns.Count];
                for (int i = 0; i < t.Columns.Count; i++)
                {
                    var kind = t.Columns[i].Kind;
                    cells[i] = CsvEscape(FormatValue(kind, row[i], csv: true), kind == ColumnKind.Text);
                }
                sb.AppendLine(string.Join(CsvSeparator, cells));
            }

            var preamble = new UTF8Encoding(true).GetPreamble();
            var body = new UTF8Encoding(false).GetBytes(sb.ToString());
            var result = new byte[preamble.Length + body.Length];
            Buffer.BlockCopy(preamble, 0, result, 0, preamble.Length);
            Buffer.BlockCopy(body, 0, result, preamble.Length, body.Length);
            return result;
        }

        private static string CsvEscape(string value, bool isText)
        {
            if (isText && value.Length > 0 && "=+-@\t\r".IndexOf(value[0]) >= 0)
                value = "'" + value;

            if (value.IndexOfAny(new[] { CsvSeparator, '"', '\n', '\r' }) >= 0)
                return "\"" + value.Replace("\"", "\"\"") + "\"";
            return value;
        }

        public static byte[] ToExcel(ReportTable t)
        {
            using var wb = new XLWorkbook();
            var ws = wb.Worksheets.Add("Hesabat");
            int cols = Math.Max(t.Columns.Count, 1);
            int r = 1;

            ws.Cell(r, 1).Value = t.Title;
            ws.Cell(r, 1).Style.Font.Bold = true;
            ws.Cell(r, 1).Style.Font.FontSize = 14;
            r++;

            ws.Cell(r, 1).Value = "Yaradılıb: " + t.GeneratedAt.ToString(DateTimeFormat, CsvCulture) + " (Bakı vaxtı)";
            ws.Cell(r, 1).Style.Font.FontColor = XLColor.Gray;
            r++;

            foreach (var (label, value) in t.Filters)
            {
                ws.Cell(r, 1).Value = label + ": " + value;
                r++;
            }

            if (t.Summary.Count > 0)
            {
                r++;
                foreach (var (label, value) in t.Summary)
                {
                    ws.Cell(r, 1).Value = label;
                    ws.Cell(r, 2).Value = value;
                    ws.Cell(r, 2).Style.Font.Bold = true;
                    r++;
                }
            }

            if (!string.IsNullOrWhiteSpace(t.Note))
            {
                r++;
                ws.Cell(r, 1).Value = t.Note;
                ws.Cell(r, 1).Style.Font.FontColor = XLColor.Red;
                r++;
            }

            r++;
            int headerRow = r;

            for (int c = 0; c < t.Columns.Count; c++)
                ws.Cell(headerRow, c + 1).Value = t.Columns[c].Header;

            var headerRange = ws.Range(headerRow, 1, headerRow, cols);
            headerRange.Style.Font.Bold = true;
            headerRange.Style.Font.FontColor = XLColor.White;
            headerRange.Style.Fill.BackgroundColor = XLColor.FromHtml("#0d6efd");
            headerRange.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;

            int firstData = headerRow + 1;
            int rowIndex = firstData;
            foreach (var row in t.Rows)
            {
                for (int c = 0; c < t.Columns.Count; c++)
                    SetCell(ws.Cell(rowIndex, c + 1), row[c]);
                rowIndex++;
            }
            int lastData = rowIndex - 1;

            if (lastData >= firstData)
            {
                for (int c = 0; c < t.Columns.Count; c++)
                {
                    var range = ws.Range(firstData, c + 1, lastData, c + 1);
                    switch (t.Columns[c].Kind)
                    {
                        case ColumnKind.Money:
                            range.Style.NumberFormat.Format = "#,##0.00";
                            break;
                        case ColumnKind.Integer:
                            range.Style.NumberFormat.Format = "0";
                            break;
                        case ColumnKind.DateTime:
                            range.Style.NumberFormat.Format = "dd.mm.yyyy hh:mm";
                            range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                            break;
                        case ColumnKind.Date:
                            range.Style.NumberFormat.Format = "dd.mm.yyyy";
                            range.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Left;
                            break;
                    }
                }
            }

            if (t.Totals != null)
            {
                int totalRow = lastData + 1;
                for (int c = 0; c < t.Columns.Count; c++)
                {
                    var cell = ws.Cell(totalRow, c + 1);
                    SetCell(cell, t.Totals[c]);
                    if (t.Columns[c].Kind == ColumnKind.Money) cell.Style.NumberFormat.Format = "#,##0.00";
                    if (t.Columns[c].Kind == ColumnKind.Integer) cell.Style.NumberFormat.Format = "0";
                }
                var totalRange = ws.Range(totalRow, 1, totalRow, cols);
                totalRange.Style.Font.Bold = true;
                totalRange.Style.Border.TopBorder = XLBorderStyleValues.Thin;
            }

            if (lastData >= firstData)
                ws.Range(headerRow, 1, lastData, cols).SetAutoFilter();

            ws.SheetView.FreezeRows(headerRow);

            try
            {
                var tableEnd = t.Totals != null ? lastData + 1 : lastData;
                ws.Columns(1, cols).AdjustToContents(headerRow, Math.Max(tableEnd, headerRow));
                for (int c = 1; c <= cols; c++)
                {
                    var col = ws.Column(c);
                    if (col.Width > 60) col.Width = 60;
                    if (col.Width < 12) col.Width = 12;
                }
            }
            catch
            {
                for (int c = 1; c <= cols; c++) ws.Column(c).Width = 20;
            }

            using var ms = new MemoryStream();
            wb.SaveAs(ms);
            return ms.ToArray();
        }

        private static void SetCell(IXLCell cell, object? v)
        {
            switch (v)
            {
                case null: break;
                case string s: cell.Value = s; break;
                case int i: cell.Value = i; break;
                case long l: cell.Value = l; break;
                case decimal d: cell.Value = d; break;
                case double db: cell.Value = db; break;
                case DateTime dt: cell.Value = dt; break;
                default: cell.Value = v.ToString(); break;
            }
        }

        public static byte[] ToPdf(ReportTable t)
        {
            var doc = Document.Create(container =>
            {
                container.Page(page =>
                {
                    page.Size(PageSizes.A4.Landscape());
                    page.Margin(24);
                    page.DefaultTextStyle(x => x.FontSize(9).FontFamily(PdfFont));

                    page.Header().Column(col =>
                    {
                        col.Item().Text(t.Title).FontSize(16).Bold();
                        col.Item().Text("Yaradılıb: " + t.GeneratedAt.ToString(DateTimeFormat, CsvCulture) + " (Bakı vaxtı)")
                            .FontColor(Colors.Grey.Darken1);

                        foreach (var (label, value) in t.Filters)
                            col.Item().Text(label + ": " + value);

                        if (t.Summary.Count > 0)
                        {
                            col.Item().PaddingTop(6).Row(row =>
                            {
                                foreach (var (label, value) in t.Summary)
                                {
                                    row.RelativeItem().Column(c =>
                                    {
                                        c.Item().Text(label).FontSize(8).FontColor(Colors.Grey.Darken1);
                                        c.Item().Text(value).Bold().FontSize(11);
                                    });
                                }
                            });
                        }

                        if (!string.IsNullOrWhiteSpace(t.Note))
                            col.Item().PaddingTop(4).Text(t.Note).FontColor(Colors.Red.Darken2);

                        col.Item().PaddingBottom(8);
                    });

                    page.Content().Table(table =>
                    {
                        table.ColumnsDefinition(c =>
                        {
                            foreach (var col in t.Columns)
                                c.RelativeColumn(col.Weight);
                        });

                        table.Header(h =>
                        {
                            foreach (var col in t.Columns)
                            {
                                var cell = h.Cell().Element(HeadCell);
                                if (IsNumeric(col.Kind)) cell.AlignRight().Text(col.Header).Bold().FontColor(Colors.White);
                                else cell.Text(col.Header).Bold().FontColor(Colors.White);
                            }
                        });

                        int idx = 0;
                        foreach (var row in t.Rows)
                        {
                            bool zebra = idx % 2 == 1;
                            for (int c = 0; c < t.Columns.Count; c++)
                            {
                                var kind = t.Columns[c].Kind;
                                var text = FormatValue(kind, row[c], csv: false);
                                var cell = table.Cell().Element(e => BodyCell(e, zebra));
                                if (IsNumeric(kind)) cell.AlignRight().Text(text);
                                else cell.Text(text);
                            }
                            idx++;
                        }

                        if (t.Totals != null)
                        {
                            for (int c = 0; c < t.Columns.Count; c++)
                            {
                                var kind = t.Columns[c].Kind;
                                var text = FormatValue(kind, t.Totals[c], csv: false);
                                var cell = table.Cell().Element(TotalCell);
                                if (IsNumeric(kind)) cell.AlignRight().Text(text).Bold();
                                else cell.Text(text).Bold();
                            }
                        }
                    });

                    page.Footer().AlignCenter().Text(x =>
                    {
                        x.DefaultTextStyle(s => s.FontSize(8).FontColor(Colors.Grey.Darken1));
                        x.Span("Səhifə ");
                        x.CurrentPageNumber();
                        x.Span(" / ");
                        x.TotalPages();
                    });
                });
            });

            return doc.GeneratePdf();
        }

        private static IContainer HeadCell(IContainer c) =>
            c.Background("#0d6efd").PaddingVertical(4).PaddingHorizontal(5);

        private static IContainer BodyCell(IContainer c, bool zebra) =>
            c.Background(zebra ? "#f3f6fa" : "#ffffff")
             .BorderBottom(0.5f).BorderColor("#dee2e6")
             .PaddingVertical(3).PaddingHorizontal(5);

        private static IContainer TotalCell(IContainer c) =>
            c.Background("#e9ecef").BorderTop(1).BorderColor("#adb5bd")
             .PaddingVertical(4).PaddingHorizontal(5);

        private static bool IsNumeric(ColumnKind k) => k == ColumnKind.Integer || k == ColumnKind.Money;

        private static string FormatValue(ColumnKind kind, object? v, bool csv)
        {
            switch (v)
            {
                case null:
                    return "";
                case DateTime dt:
                    return dt.ToString(kind == ColumnKind.Date ? DateFormat : DateTimeFormat, CsvCulture);
                case decimal d:
                    return d.ToString(csv ? "0.00" : "#,##0.00", CsvCulture);
                case double db:
                    return db.ToString(csv ? "0.00" : "#,##0.00", CsvCulture);
                case int i:
                    return i.ToString(CsvCulture);
                case long l:
                    return l.ToString(CsvCulture);
                default:
                    return v.ToString() ?? "";
            }
        }
    }
}