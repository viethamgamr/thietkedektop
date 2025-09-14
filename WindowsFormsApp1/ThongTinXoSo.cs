using System;
using System.Collections.Generic;

public class ThongTinXoSo
{
    public DateTime Ngay { get; set; }
    public string Mien { get; set; }
    public Dictionary<string, List<string>> GiaiThuong { get; set; } = new Dictionary<string, List<string>> { };
}
