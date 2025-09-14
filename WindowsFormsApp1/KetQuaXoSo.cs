using System;
using System.Collections.Generic;

namespace WindowsFormsApp1
{
    public class KetQuaXoSo
    {
        public string Mien { get; set; }
        public Dictionary<DateTime, Dictionary<string, List<string>>> LichSuKetQua { get; set; }

        public KetQuaXoSo(string mien)
        {
            Mien = mien;
            LichSuKetQua = new Dictionary<DateTime, Dictionary<string, List<string>>>();
        }

        public bool ThemKetQuaTheoNgay(DateTime ngay, Dictionary<string, List<string>> danhSachGiai, bool capNhat = false)
        {
            if (LichSuKetQua.ContainsKey(ngay))
            {
                if (capNhat) { LichSuKetQua[ngay] = danhSachGiai; return true; }
                return false;
            }
            LichSuKetQua.Add(ngay, danhSachGiai);
            return true;
        }

        public Dictionary<string, List<string>> LayKetQuaTheoNgay(DateTime ngay)
        {
            return LichSuKetQua.ContainsKey(ngay) ? LichSuKetQua[ngay] : null;
        }
    }
}