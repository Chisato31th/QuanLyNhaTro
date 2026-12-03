namespace QuanLyNhaTro.Services;

/// <summary>Kết quả của một nghiệp vụ trong Service. Controller đẩy lỗi vào ModelState hoặc TempData.</summary>
public class KetQua
{
    public bool ThanhCong { get; init; }
    public string? ThongBao { get; init; }
    /// <summary>Tên thuộc tính (trên ViewModel) gắn với lỗi; rỗng = lỗi chung.</summary>
    public string TruongLoi { get; init; } = "";

    public static KetQua Ok(string? thongBao = null) => new() { ThanhCong = true, ThongBao = thongBao };
    public static KetQua Loi(string thongBao, string truong = "") => new() { ThanhCong = false, ThongBao = thongBao, TruongLoi = truong };
}

public class KetQua<T> : KetQua
{
    public T? DuLieu { get; init; }

    public static KetQua<T> Ok(T duLieu, string? thongBao = null) => new() { ThanhCong = true, DuLieu = duLieu, ThongBao = thongBao };
    public static new KetQua<T> Loi(string thongBao, string truong = "") => new() { ThanhCong = false, ThongBao = thongBao, TruongLoi = truong };
}
