using Microsoft.EntityFrameworkCore;

namespace QuanLyNhaTro.Helpers;

/// <summary>Danh sách có phân trang (mặc định 15 dòng/trang).</summary>
public class DanhSachTrang<T>
{
    public const int KichThuocMacDinh = 15;

    public List<T> Items { get; init; } = new();
    public int Trang { get; init; }
    public int KichThuoc { get; init; }
    public int TongSoDong { get; init; }
    public int TongSoTrang => Math.Max(1, (int)Math.Ceiling(TongSoDong / (double)KichThuoc));
    /// <summary>Số thứ tự của dòng đầu tiên trên trang (dùng cho cột STT).</summary>
    public int ViTriDau => (Trang - 1) * KichThuoc;

    public ThongTinPhanTrang ThongTin => new(Trang, TongSoTrang, TongSoDong);

    public static async Task<DanhSachTrang<T>> TaoAsync(IQueryable<T> query, int trang, int kichThuoc = KichThuocMacDinh)
    {
        var tong = await query.CountAsync();
        var soTrang = Math.Max(1, (int)Math.Ceiling(tong / (double)kichThuoc));
        trang = Math.Clamp(trang, 1, soTrang);
        var items = await query.Skip((trang - 1) * kichThuoc).Take(kichThuoc).ToListAsync();
        return new DanhSachTrang<T> { Items = items, Trang = trang, KichThuoc = kichThuoc, TongSoDong = tong };
    }

    public static DanhSachTrang<T> Tao(IEnumerable<T> nguon, int trang, int kichThuoc = KichThuocMacDinh)
    {
        var list = nguon as IList<T> ?? nguon.ToList();
        var soTrang = Math.Max(1, (int)Math.Ceiling(list.Count / (double)kichThuoc));
        trang = Math.Clamp(trang, 1, soTrang);
        return new DanhSachTrang<T>
        {
            Items = list.Skip((trang - 1) * kichThuoc).Take(kichThuoc).ToList(),
            Trang = trang, KichThuoc = kichThuoc, TongSoDong = list.Count
        };
    }
}

public record ThongTinPhanTrang(int Trang, int TongSoTrang, int TongSoDong);
