using System;
using System.Collections.Generic;
using System.Linq;

namespace WindowsFormsApp1
{
    public class XoSoManager
    {
        public List<KetQuaXoSo> DanhSachKetQua { get; set; }

        public XoSoManager()
        {
            DanhSachKetQua = new List<KetQuaXoSo>
            {
                new KetQuaXoSoMienBac(),
                new KetQuaXoSoMienTrung(),
                new KetQuaXoSoMienNam()
            };

            // (Tuỳ chọn) seed dữ liệu hôm nay để test nhanh (xoá nếu không muốn)
            var sample = new Dictionary<string, List<string>>
            {
                {"Dac Biet", new List<string>{ "123456" }},
                {"Nhat",     new List<string>{ "65432" }},
                {"Nhi",      new List<string>{ "11111", "22222" }}
            };
            DanhSachKetQua[0].ThemKetQuaTheoNgay(DateTime.Today, sample, capNhat: true);
        }

        public KetQuaXoSo LayDoiTuongMien(string mien)
            => DanhSachKetQua.FirstOrDefault(x => x.Mien.Equals(mien, StringComparison.OrdinalIgnoreCase));

        public Dictionary<string, List<string>> TraCuuKetQua(string mien, DateTime ngay)
            => LayDoiTuongMien(mien)?.LayKetQuaTheoNgay(ngay);

        public bool KiemTraTrungThuong(string so, string mien, DateTime ngay)
        {
            var kq = TraCuuKetQua(mien, ngay);
            return kq != null && kq.Values.SelectMany(v => v).Any(v => v == so);
        }
    }
}