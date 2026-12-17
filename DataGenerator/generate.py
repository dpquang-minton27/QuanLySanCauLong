"""Generate an offline, repeatable, entirely fictional Vietnamese sports sample."""
from datetime import date, datetime, time, timedelta
from pathlib import Path
import random
import xml.etree.ElementTree as ET

BASE = date(2000, 6, 5)  # Monday. Runtime rebases to the matching weekday.
RNG = random.Random(521906)
TABLES = ("ThongTinCoSo", "SanCauLong", "KhungGioHoatDong", "BangGiaSan", "KhachHang",
          "NhanVien", "DatSan", "ChiTietGiaDatSan", "HoaDon")
EMPLOYEES = [
    ("Quản trị trình diễn", "Quản lý cơ sở"), ("Nhân viên trình diễn", "Trưởng ca"),
    ("Huỳnh Quốc Thiên", "Lễ tân"), ("Võ Thùy Thanh Hạ", "Thu ngân"),
    ("Phan Đình Duy", "Trực ca sáng"), ("Trương Hải Lam", "Trực ca chiều"),
    ("Đặng Anh Kiệt", "Trực ca tối"), ("Lê Vũ Thu Ngân", "Vận hành sân"),
    ("Bùi Thiện Phát", "Vận hành sân"),
]
SURNAMES = "Nguyễn Trần Lê Phạm Võ Huỳnh Phan Đặng Bùi Hồ Đỗ Ngô Trương Đoàn Lý Mai Cao".split()
MIDDLE = "Minh Khánh Thanh Quốc Hải Gia Ngọc Bảo Đức Văn Thị Thu Nhật Hồng Hoàng Xuân Thùy Tường Vĩnh Quỳnh Phúc".split()
GIVEN = "An Anh Châu Duy Đông Dương Giang Hạnh Hiếu Huy Hương Khang Khôi Kiên Lam Linh Long Mai My Nam Nga Ngân Nhi Như Phát Phong Phúc Phương Quân Quỳnh Quyên Sơn Tâm Thảo Thiện Thịnh Trang Trâm Trí Trung Tùng Uyên Việt Vân Vy Yến".split()
AREAS = ("Hòa Xuân", "Cẩm Lệ", "Hải Châu", "Ngũ Hành Sơn", "Thanh Khê", "Sơn Trà", "Liên Chiểu", "Hòa Vang")
WINDOWS = ((10, 16), (16, 32), (32, 44), (44, 46))


def iso_slot(day, slot):
    return datetime.combine(day, time(slot // 2, 30 * (slot % 2))).isoformat()


def generate(directory):
    roots = {name: ET.Element("DanhSach" + name) for name in TABLES}

    def add(table, **values):
        item = ET.SubElement(roots[table], table)
        for key, value in values.items():
            ET.SubElement(item, key).text = str(value)

    add("ThongTinCoSo", Id=1, Ten="Dương Gia HX · Mô phỏng đồ án",
        DiaChi="207 Quách Thị Trang, Hòa Xuân, Đà Nẵng (địa chỉ tham khảo)",
        DienThoai="Không dùng để liên hệ", Email="", BuocPhut=30,
        LamTron="TheoPhut", TieuDeHoaDon="Chứng từ trình diễn", TienTe="VND")
    for weekday in range(7):
        add("KhungGioHoatDong", Id=weekday + 1, Thu=weekday, Mo="05:00:00", Dong="23:00:00", Nghi="false")

    def rate(weekday, band):
        return 80000 if band == 2 else (70000 if weekday in (0, 6) else 60000)

    for court in range(1, 7):
        code = f"S{court:02}"
        add("SanCauLong", MaSan=code, TenSan=f"Sân cầu lông {court:02}", DonGia=60000, TrangThai="HoatDong")
        for weekday in range(7):
            for band, (lo, hi) in enumerate(WINDOWS):
                add("BangGiaSan", MaGia=f"G{court:02}{weekday}{band}", MaSan=code, Thu=weekday,
                    TuGio=iso_slot(BASE, lo)[11:], DenGio=iso_slot(BASE, hi)[11:], DonGia=rate(weekday, band),
                    HieuLucTu=BASE-timedelta(days=90), ApDung="true")

    names = {name for name, _ in EMPLOYEES}
    for index in range(1, 271):
        while True:
            parts = [RNG.choice(SURNAMES)] + RNG.sample(MIDDLE, RNG.choices([1, 2], [85, 15])[0]) + [RNG.choice(GIVEN)]
            name = " ".join(parts)
            if name.isascii():
                parts[1] = "Ngọc" if index % 2 else "Thảo"
                name = " ".join(parts)
            if name not in names and parts[-1] not in parts[:-1]:
                names.add(name)
                break
        add("KhachHang", MaKH=f"KH{index:04}", HoTen=name, SoDienThoai="0000000000", DiaChi=f"{RNG.choice(AREAS)}, Đà Nẵng")
    for index, (name, role) in enumerate(EMPLOYEES, 1):
        add("NhanVien", MaNV=f"NV{index:04}", HoTen=name, SoDienThoai="0000000000", ChucVu=role)

    frequent = [(RNG.choice((11, 12, 32, 33, 34, 35, 36, 37, 38, 42)), RNG.randrange(1, 7))
                for _ in range(44)]
    booking = 0
    for offset in range(-90, 21):  # Extra week lets runtime select any start weekday.
        day = BASE + timedelta(days=offset)
        weekday = (day.weekday() + 1) % 7
        weekend = weekday in (0, 6)
        occupied = {court: set() for court in range(1, 7)}
        customer_slots = {}
        for _ in range(RNG.randint(21, 26) if weekend else RNG.randint(15, 23)):
            group = RNG.choices(("frequent", "weekend", "flex", "new"),
                                (34, 26 if weekend else 3, 39, 12 if offset >= -15 else 0))[0]
            if group == "frequent":
                cust = RNG.randint(1, 44)
                preferred, court = frequent[cust-1]
                first = [preferred, preferred + 1, preferred - 1]
            else:
                cust = RNG.randint(45, 103) if group == "weekend" else (RNG.randint(104, 234) if group == "flex" else RNG.randint(235, 270))
                court = RNG.choices(range(1, 7), (22, 21, 18, 14, 13, 12))[0]
                first = []
            length = RNG.choices((1, 2, 3, 4, 5, 6), (6, 31, 26, 24, 7, 6 if weekend else 3))[0]
            possible = list(range(10, 47 - length))
            weights = [6 if s < 16 else 2 if s < 28 else 5 if s < 34 else 17 if s < 40 else 10 for s in possible]
            first += RNG.choices(possible, weights, k=24)
            for slot in first:
                slots = set(range(slot, slot + length))
                if not 10 <= slot < slot + length <= 46 or occupied[court] & slots or customer_slots.get(cust, set()) & slots:
                    continue
                occupied[court].update(slots)
                customer_slots.setdefault(cust, set()).update(slots)
                booking += 1
                key = f"DS{booking:08}"
                start, end = iso_slot(day, slot), iso_slot(day, slot + length)
                cancelled = RNG.random() < .07
                bands = [(band, max(lo, slot), min(hi, slot + length))
                         for band, (lo, hi) in enumerate(WINDOWS) if lo < slot + length and hi > slot]
                add("DatSan", MaDatSan=key, MaSan=f"S{court:02}", MaKH=f"KH{cust:04}",
                    MaNV=f"NV{RNG.randint(3,9):04}", ThoiGianBatDau=start, ThoiGianKetThuc=end,
                    DonGiaApDung=rate(weekday, bands[0][0]), TrangThai="DaHuy" if cancelled else "HoanThanh",
                    **({} if cancelled else {"KetThucSuDung": end}))
                for band, lo, hi in bands:
                    add("ChiTietGiaDatSan", MaDatSan=key, BatDau=iso_slot(day, lo),
                        KetThuc=iso_slot(day, hi), DonGia=rate(weekday, band), MaGia=f"G{court:02}{weekday}{band}")
                if not cancelled:
                    paid = datetime.fromisoformat(end) + timedelta(minutes=4)
                    add("HoaDon", MaHD=f"HD{booking:08}", MaDatSan=key, NgayThanhToan=paid.isoformat(),
                        TongTien=sum((hi-lo)*rate(weekday, band)//2 for band, lo, hi in bands))
                break
    directory.mkdir(parents=True, exist_ok=True)
    for name, root in roots.items():
        ET.indent(root)
        ET.ElementTree(root).write(directory / f"{name}.xml", encoding="utf-8", xml_declaration=True)
    return {name: len(root) for name, root in roots.items()}


if __name__ == "__main__":
    print(generate(Path(__file__).resolve().parents[1] / "QuanLySanCauLong" / "DemoData"))
