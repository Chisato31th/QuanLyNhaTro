namespace QuanLyNhaTro.Helpers;

/// <summary>Đọc số tiền thành chữ tiếng Việt. Ví dụ 3097500 → "Ba triệu không trăm chín mươi bảy nghìn năm trăm đồng".</summary>
public static class DocSo
{
    private static readonly string[] ChuSo = { "không", "một", "hai", "ba", "bốn", "năm", "sáu", "bảy", "tám", "chín" };
    private static readonly string[] DonVi = { "", "nghìn", "triệu", "tỷ", "nghìn tỷ", "triệu tỷ" };

    public static string ThanhChu(decimal soTien)
    {
        long so = (long)Math.Round(Math.Abs(soTien));
        if (so == 0) return "Không đồng";

        // Tách thành các nhóm 3 chữ số từ phải sang trái
        var nhom = new List<int>();
        while (so > 0) { nhom.Add((int)(so % 1000)); so /= 1000; }

        var phan = new List<string>();
        for (int i = nhom.Count - 1; i >= 0; i--)
        {
            if (nhom[i] == 0) continue;
            bool docDayDu = i < nhom.Count - 1; // không phải nhóm cao nhất → đọc đủ "không trăm", "linh"
            var chu = DocBaSo(nhom[i], docDayDu);
            phan.Add(string.IsNullOrEmpty(DonVi[i]) ? chu : chu + " " + DonVi[i]);
        }

        var kq = string.Join(" ", phan).Trim();
        if (soTien < 0) kq = "âm " + kq;
        return char.ToUpper(kq[0]) + kq[1..] + " đồng";
    }

    private static string DocBaSo(int n, bool docDayDu)
    {
        int tram = n / 100, chuc = n % 100 / 10, dv = n % 10;
        var kq = new List<string>();

        if (docDayDu || tram > 0) kq.Add(ChuSo[tram] + " trăm");
        if (chuc == 0 && dv == 0) return string.Join(" ", kq);

        if (chuc == 0)
        {
            if (docDayDu || tram > 0) kq.Add("linh");
        }
        else if (chuc == 1) kq.Add("mười");
        else kq.Add(ChuSo[chuc] + " mươi");

        if (dv == 1 && chuc > 1) kq.Add("mốt");
        else if (dv == 5 && chuc > 0) kq.Add("lăm");
        else if (dv > 0) kq.Add(ChuSo[dv]);

        return string.Join(" ", kq);
    }
}
