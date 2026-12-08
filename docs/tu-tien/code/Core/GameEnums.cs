using System;

namespace TuTien
{
    // =====================================================================
    //  ENUM DÙNG CHUNG – mọi hệ thống khác đều đọc từ đây nên không bị lệch.
    // =====================================================================

    /// <summary>Ngũ hành cơ bản + 5 hệ biến dị. Dùng làm chỉ số iLinhCan và hệ sát thương.</summary>
    public enum SpiritElement
    {
        None = 0,
        Kim = 1,   // Kim
        Mộc = 2,   // Mộc
        Thủy = 3,  // Thủy
        Hỏa = 4,   // Hỏa
        Thổ = 5,   // Thổ
        Lôi = 6,   // biến dị
        Băng = 7,
        Phong = 8,
        Ám = 9,
        Quang = 10
    }

    /// <summary>Phẩm chất linh căn quyết định tốc độ tu luyện. Xếp tăng dần.</summary>
    public enum SpiritRootQuality
    {
        PhepLinhCan = 0,   // Phế linh căn: 5 hệ tạp – x0.50
        TapLinhCan = 1,    // Tạp linh căn: 3–4 hệ  – x0.80
        ChanLinhCan = 2,   // Chân linh căn: 2 hệ  – x1.20
        DiaLinhCan = 3,    // Địa linh căn: 1 hệ  – x1.80
        ThienLinhCan = 4,  // Thiên linh căn / Hỗn Độn thể – x2.50..3.00
    }

    /// <summary>Phẩm cấp vật phẩm, tăng dần theo đúng thứ tự màu trong tài liệu.</summary>
    public enum ItemQuality
    {
        PhamPham = 0,    // Phàm phẩm – trắng
        LinhPham = 1,    // Linh phẩm – xanh lục
        BaoPham = 2,     // Bảo phẩm  – xanh lam
        HuyenPham = 3,   // Huyền phẩm – tím
        DiaPham = 4,     // Địa phẩm  – cam
        ThienPham = 5,   // Thiên phẩm – đỏ
        TienPham = 6,    // Tiên phẩm – vàng kim
    }

    /// <summary>Loại vật phẩm – dùng cho bộ lọc túi đồ và slot trang bị.</summary>
    public enum ItemCategory
    {
        DanDuoc = 0,     // Đan dược
        DuocLieu = 1,    // Dược liệu / linh thảo
        PhapBao = 2,     // Pháp bảo (phi kiếm, ấn, lò)
        BiTich = 3,      // Bí tịch / công pháp
        NguyenLieu = 4,  // Nguyên liệu khác
        LinhThach = 5,   // Linh thạch (tiền tệ)
    }

    /// <summary>Chỉ số cộng thêm từ trang bị / buff / đan dược.</summary>
    public enum StatType
    {
        MaxHealth = 0,
        MaxSpirit = 1,
        Attack = 2,
        Defense = 3,
        MoveSpeed = 4,
        CritChance = 5,
        CritDamage = 6,
        DivineSense = 7,
        DamageReduction = 8,
        Lifesteal = 9,
    }

    /// <summary>Cách một modifier tác động lên chỉ số gốc.</summary>
    public enum ModifierKind
    {
        Flat = 0,        // +50 Công
        Percent = 1,     // +12% Công (cộng dồn tuyến tính giữa các nguồn Percent)
        Override = 2,    // ghi đè tuyệt đối (hiếm, dùng cho debuff "Đạo Thương")
    }

    /// <summary>Hệ số nhân tu luyện theo môi trường (linh khí quanh động phủ).</summary>
    public enum SpiritDensity
    {
        NhieuMaKhi = 0,   // 0.5x – vùng ma khí, không nên ngồi lâu
        Thuong = 1,       // 1.0x
        LinhMach = 2,     // 1.6x – động phủ có linh mạch
        TienThien = 3,    // 2.5x – phúc địa / trận pháp tụ linh
    }

    /// <summary>Loại lôi kiếp.</summary>
    public enum TribulationType
    {
        KhongCo = 0,
        TamCuu = 3,    // Tam Cửu Thiên Kiếp – 3 đạo
        LucCuu = 6,    // Lục Cửu Thiên Kiếp – 6 đạo
        CuuCuu = 9,    // Cửu Cửu Thiên Kiếp – 9 đạo
    }

    /// <summary>Công dụng tức thời của đan dược khi bấm sử dụng trong túi.</summary>
    public enum ConsumableKind
    {
        HealHealth = 0,
        HealSpirit = 1,
        BoostCultivation = 2,
        CureDaoThuong = 3,   // chữa debuff Đạo Thương
        BreakthroughPill = 4 // Phá cảnh đan: + tỷ lệ đột phá
    }

    /// <summary>Các lớp UI nhận sự kiện đóng khi bấm một popup mới (chống chồng popup).</summary>
    public static class UILayer
    {
        public const int Hud = 10;
        public const int Panel = 20;
        public const int Popup = 30;
        public const int Overlay = 40;   // bảng offline, kết quả độ kiếp
        public const int Transition = 50; // loading, wipe
    }
}
