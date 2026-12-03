using ClosedXML.Excel;

namespace QuanLyNhaTro.Helpers;

/// <summary>Xuất bảng dữ liệu ra file Excel (ClosedXML).</summary>
public static class XuatExcel
{
    public const string ContentType = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    /// <summary>
    /// Tạo file Excel từ danh sách dòng. Cột có tên trong <paramref name="cotTien"/> được định dạng tiền "#,##0".
    /// </summary>
    public static byte[] Tao(string tieuDe, string[] tieuDeCot, IEnumerable<object?[]> dongs, ISet<int>? cotTien = null, object?[]? dongTong = null)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("DuLieu");
        ws.Cell(1, 1).Value = tieuDe;
        ws.Range(1, 1, 1, tieuDeCot.Length).Merge().Style.Font.SetBold().Font.SetFontSize(14);
        ws.Cell(2, 1).Value = $"Xuất lúc {DateTime.Now:dd/MM/yyyy HH:mm}";
        ws.Cell(2, 1).Style.Font.SetItalic();

        for (int c = 0; c < tieuDeCot.Length; c++)
        {
            var cell = ws.Cell(4, c + 1);
            cell.Value = tieuDeCot[c];
            cell.Style.Font.SetBold().Fill.SetBackgroundColor(XLColor.LightGray).Border.SetOutsideBorder(XLBorderStyleValues.Thin);
        }

        int r = 5;
        void GhiDong(object?[] d, bool dam)
        {
            for (int c = 0; c < d.Length; c++)
            {
                var cell = ws.Cell(r, c + 1);
                cell.Value = d[c] switch
                {
                    null => Blank.Value,
                    decimal m => m,
                    int i => i,
                    double db => db,
                    DateTime dt => dt,
                    _ => d[c]!.ToString()
                };
                if (d[c] is DateTime) cell.Style.DateFormat.Format = "dd/MM/yyyy";
                if (cotTien?.Contains(c) == true) cell.Style.NumberFormat.Format = "#,##0";
                cell.Style.Border.SetOutsideBorder(XLBorderStyleValues.Thin);
                if (dam) cell.Style.Font.SetBold();
            }
            r++;
        }
        foreach (var d in dongs) GhiDong(d, false);
        if (dongTong != null) GhiDong(dongTong, true);

        ws.Columns().AdjustToContents();
        using var ms = new MemoryStream();
        wb.SaveAs(ms);
        return ms.ToArray();
    }
}
