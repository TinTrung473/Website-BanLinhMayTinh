CREATE DATABASE WebsiteBanLinhKienMayTinh;
GO
USE WebsiteBanLinhKienMayTinh;
GO
CREATE TABLE Categories (
MaCategory INT PRIMARY KEY IDENTITY(1,1),
TenCategory NVARCHAR(100) NOT NULL,
MoTa NVARCHAR(500) NULL
);
CREATE TABLE Brands (
MaBrand INT PRIMARY KEY IDENTITY(1,1),
TenBrand NVARCHAR(100) NOT NULL,
QuocGia NVARCHAR(50) NULL,
Website NVARCHAR(200) NULL
);
CREATE TABLE Products (
MaProduct INT PRIMARY KEY IDENTITY(1,1),
TenProduct NVARCHAR(250) NOT NULL,
MaCategory INT NOT NULL,
MaBrand INT NOT NULL,
Gia DECIMAL(18,2) NOT NULL,
SoLuongTon INT NOT NULL DEFAULT 0,
MoTa NVARCHAR(MAX) NULL,
NgayTao DATETIME2 NOT NULL DEFAULT GETDATE(),
TrangThai NVARCHAR(20) NOT NULL DEFAULT 'Active',
FOREIGN KEY (MaCategory) REFERENCES Categories(MaCategory),
FOREIGN KEY (MaBrand) REFERENCES Brands(MaBrand)
);
CREATE TABLE Images (
MaImage INT PRIMARY KEY IDENTITY(1,1),
MaProduct INT NOT NULL,
DuongDan NVARCHAR(300) NOT NULL,
IsMain BIT NOT NULL DEFAULT 1,
FOREIGN KEY (MaProduct) REFERENCES Products(MaProduct)
);
CREATE TABLE Banners (
MaBanner INT PRIMARY KEY IDENTITY(1,1),
DuongDan NVARCHAR(300) NOT NULL,
TieuDe NVARCHAR(200) NULL,
MoTa NVARCHAR(500) NULL,
Link NVARCHAR(300) NULL,
ThuTu INT NOT NULL DEFAULT 0
);
CREATE TABLE Users (
MaUser INT PRIMARY KEY IDENTITY(1,1),
HoTen NVARCHAR(150) NOT NULL,
Email NVARCHAR(150) NOT NULL UNIQUE,
MatKhau NVARCHAR(150) NOT NULL,
SoDienThoai NVARCHAR(20) NULL,
DiaChi NVARCHAR(300) NULL,
VaiTro NVARCHAR(20) NOT NULL DEFAULT 'Customer',
NgayTao DATETIME2 NOT NULL DEFAULT GETDATE()
);
CREATE TABLE Orders (
MaOrder INT PRIMARY KEY IDENTITY(1,1),
MaUser INT NOT NULL,
NgayDat DATETIME2 NOT NULL DEFAULT GETDATE(),
TongTien DECIMAL(18,2) NOT NULL,
TrangThai NVARCHAR(50) NOT NULL DEFAULT 'ChoXacNhan',
DiaChiGiao NVARCHAR(300) NULL,
SoDienThoai NVARCHAR(20) NULL,
GhiChu NVARCHAR(500) NULL,
FOREIGN KEY (MaUser) REFERENCES Users(MaUser)
);
CREATE TABLE OrderDetails (
MaOrderDetail INT PRIMARY KEY IDENTITY(1,1),
MaOrder INT NOT NULL,
MaProduct INT NOT NULL,
SoLuong INT NOT NULL,
DonGia DECIMAL(18,2) NOT NULL,
FOREIGN KEY (MaOrder) REFERENCES Orders(MaOrder),
FOREIGN KEY (MaProduct) REFERENCES Products(MaProduct)
);
ALTER TABLE Orders ADD PhuongThucThanhToan NVARCHAR(50) NULL;
ALTER TABLE Orders ADD MaGiaoDich NVARCHAR(100) NULL;
CREATE TABLE Reviews (
MaReview INT PRIMARY KEY IDENTITY(1,1),
MaProduct INT NOT NULL,
MaUser INT NOT NULL,
DiemDanhGia INT NOT NULL CHECK (DiemDanhGia BETWEEN 1 AND 5),
NoiDung NVARCHAR(1000) NOT NULL,
NgayDanhGia DATETIME2 NOT NULL DEFAULT GETDATE(),
FOREIGN KEY (MaProduct) REFERENCES Products(MaProduct),
FOREIGN KEY (MaUser) REFERENCES Users(MaUser)
);
INSERT INTO Categories (TenCategory, MoTa) VALUES
(N'CPU - Bộ xử lý', N'Bộ xử lý trung tâm Intel và AMD'),
(N'Bo mạch chủ', N'Mainboard cho CPU Intel và AMD'),
(N'RAM - Bộ nhớ', N'RAM DDR4 DDR5 các hãng'),
(N'Card đồ họa - VGA', N'Card màn hình NVIDIA RTX và AMD Radeon'),
(N'Ổ cứng SSD', N'SSD NVMe và SATA tốc độ cao'),
(N'Nguồn máy tính - PSU', N'Nguồn 80+ Bronze Gold các công suất'),
(N'Vỏ máy tính - Case', N'Case PC airflow và gaming'),
(N'Màn hình máy tính', N'Màn hình IPS 1080p 1440p 144Hz 4K'),
(N'Bàn phím', N'Bàn phím cơ và gaming'),
(N'Chuột máy tính', N'Chuột gaming và không dây');
INSERT INTO Brands (TenBrand, QuocGia, Website) VALUES
(N'Intel', N'Mỹ', N'intel.com'),
(N'AMD', N'Mỹ', N'amd.com'),
(N'ASUS', N'Đài Loan', N'asus.com'),
(N'MSI', N'Đài Loan', N'msi.com'),
(N'Gigabyte', N'Đài Loan', N'gigabyte.com'),
(N'Kingston', N'Mỹ', N'kingston.com'),
(N'Corsair', N'Mỹ', N'corsair.com'),
(N'Samsung', N'Hàn Quốc', N'samsung.com'),
(N'Western Digital', N'Mỹ', N'wd.com'),
(N'Logitech', N'Thụy Sĩ', N'logitech.com');
INSERT INTO Products (TenProduct, MaCategory, MaBrand, Gia, SoLuongTon, MoTa, TrangThai) VALUES
(N'CPU Intel Core i3-12100F', 1, 1, 2890000, 42, N'4 nhân 8 luồng 3.3GHz boost 4.3GHz socket 1700', N'Active'),
(N'CPU Intel Core i5-12400F', 1, 1, 4490000, 35, N'6 nhân 12 luồng 2.5GHz boost 4.4GHz hiệu năng tốt', N'Active'),
(N'CPU Intel Core i7-12700F', 1, 1, 7290000, 18, N'12 nhân 20 luồng boost 4.9GHz cho gaming và làm việc', N'Active'),
(N'CPU AMD Ryzen 5 5600X', 1, 2, 4190000, 28, N'6 nhân 12 luồng 3.7GHz boost 4.6GHz socket AM4', N'Active'),
(N'CPU AMD Ryzen 7 5700X', 1, 2, 5790000, 22, N'8 nhân 16 luồng boost 4.6GHz giá trị cao', N'Active'),
(N'Bo mạch chủ ASUS PRIME B760M-A WiFi', 2, 3, 3490000, 25, N'Socket 1700 DDR4 mATX WiFi 6 2.5Gb LAN', N'Active'),
(N'Bo mạch chủ MSI MAG B650 TOMAHAWK WIFI', 2, 4, 5490000, 15, N'Socket AM5 DDR5 ATX WiFi 6E 3 M.2', N'Active'),
(N'Bo mạch chủ Gigabyte B760M DS3H AX', 2, 5, 3190000, 30, N'Socket 1700 DDR5 mATX WiFi 6E HDMI', N'Active'),
(N'RAM Kingston Fury Beast 16GB (2x8GB) DDR4 3200MHz', 3, 6, 890000, 95, N'Kit 2 thanh 3200MHz CL16 heatsink đen', N'Active'),
(N'RAM Corsair Vengeance LPX 32GB (2x16GB) DDR4 3600MHz', 3, 7, 1850000, 48, N'Kit 32GB 3600MHz CL18 hỗ trợ XMP', N'Active'),
(N'Card đồ họa ASUS Dual RTX 4060 8GB', 4, 3, 8490000, 20, N'RTX 4060 8GB GDDR6 DLSS 3 2 quạt', N'Active'),
(N'Card đồ họa MSI RTX 4070 VENTUS 2X 12GB', 4, 4, 13490000, 12, N'RTX 4070 12GB GDDR6X 1440p gaming', N'Active'),
(N'Card đồ họa Gigabyte RX 7600 GAMING OC 8GB', 4, 5, 9490000, 15, N'AMD RX 7600 8GB RDNA3 FSR 3 2 quạt', N'Active'),
(N'SSD Samsung 980 PRO 1TB NVMe PCIe 4.0', 5, 8, 2190000, 55, N'Đọc 7000MB/s ghi 5100MB/s 1TB DRAM cache', N'Active'),
(N'SSD Kingston NV2 1TB NVMe PCIe 4.0', 5, 6, 1390000, 70, N'Đọc 3500MB/s 1TB giá tốt cho boot và game', N'Active'),
(N'SSD Western Digital WD Black SN850X 2TB', 5, 9, 4490000, 25, N'Đọc 7300MB/s 2TB cao cấp gaming', N'Active'),
(N'Nguồn Corsair RM750e 750W 80+ Gold', 6, 7, 2190000, 38, N'750W Gold fully modular ATX 3.0', N'Active'),
(N'Nguồn MSI MAG A650BN 650W 80+ Bronze', 6, 4, 1290000, 42, N'650W Bronze ổn định cho build tầm trung', N'Active'),
(N'Case Corsair 4000D Airflow', 7, 7, 1890000, 32, N'Mid-tower kính cường lực 2 fan airflow tốt', N'Active'),
(N'Case Lian Li Lancool 205 Mesh', 7, 3, 1590000, 28, N'Mid-tower mesh front 2 fan ARGB', N'Active'),
(N'Màn hình ASUS TUF Gaming VG27AQ 27 inch QHD 165Hz', 8, 3, 8490000, 14, N'27 inch IPS 2560x1440 165Hz G-Sync HDR', N'Active'),
(N'Màn hình MSI Optix G241 24 inch FHD 144Hz', 8, 4, 3190000, 26, N'24 inch IPS 1080p 144Hz 1ms FreeSync', N'Active'),
(N'Bàn phím cơ Corsair K70 RGB PRO', 9, 7, 2790000, 22, N'Cherry MX Red RGB full size aluminum', N'Active'),
(N'Bàn phím cơ Logitech G Pro X TKL', 9, 10, 2490000, 18, N'GX Red hotswap RGB compact', N'Active'),
(N'Chuột gaming Logitech G102 Lightsync', 10, 10, 490000, 65, N'8000 DPI RGB 6 nút dây USB giá rẻ', N'Active'),
(N'Chuột gaming Razer DeathAdder V2', 10, 3, 1190000, 35, N'20000 DPI 8 nút ergonomic RGB', N'Active');
INSERT INTO Images (MaProduct, DuongDan, IsMain) VALUES
(1, N'img/1.jpg', 1),
(2, N'img/2.jpg', 1),
(3, N'img/3.jpg', 1),
(4, N'img/4.jpg', 1),
(5, N'img/5.jpg', 1),
(6, N'img/6.jpg', 1),
(7, N'img/7.jpg', 1),
(8, N'img/8.jpg', 1),
(9, N'img/9.jpg', 1),
(10, N'img/10.jpg', 1),
(11, N'img/11.jpg', 1),
(12, N'img/12.jpg', 1);
INSERT INTO Banners (DuongDan, TieuDe, MoTa, Link, ThuTu) VALUES
(N'img/banner/banner_01.jpg', N'Khuyến mãi CPU Intel & AMD', N'Giảm sâu các mẫu CPU mạnh sẵn hàng build PC', N'/products?category=1', 1),
(N'img/banner/banner_02.jpg', N'Card đồ họa RTX 40 Series', N'RTX 4060 4070 chính hãng giá tốt DLSS 3', N'/products?category=4', 2),
(N'img/banner/banner_03.jpg', N'SSD NVMe tốc độ cao', N'980 PRO 990 PRO SN850X giảm sốc freeship', N'/products?category=5', 3),
(N'img/banner/banner_04.jpg', N'Build PC Gaming trọn gói', N'Tư vấn cấu hình theo ngân sách lắp ráp miễn phí', N'/build-pc', 4);
INSERT INTO Users (HoTen, Email, MatKhau, SoDienThoai, DiaChi, VaiTro) VALUES
(N'Nguyễn Văn Admin', N'admin@linhkienpc.vn', N'admin123', N'0901234567', N'123 Nguyễn Trãi Quận 1 TP.HCM', N'Admin'),
(N'Trần Thị Mai', N'mai.tran@gmail.com', N'customer123', N'0912345678', N'45 Lê Lợi Quận 3 TP.HCM', N'Customer'),
(N'Lê Văn Hùng', N'hung.le@yahoo.com', N'customer123', N'0923456789', N'78 Trần Hưng Đạo Quận 5 TP.HCM', N'Customer'),
(N'Phạm Thị Lan', N'lan.pham@hotmail.com', N'customer123', N'0934567890', N'12 Phạm Ngũ Lão Quận 1 TP.HCM', N'Customer'),
(N'Nguyễn Minh Tuấn', N'tuan.nguyen@outlook.com', N'customer123', N'0945678901', N'56 Võ Văn Tần Quận 3 TP.HCM', N'Customer'),
(N'Hoàng Thị Hương', N'huong.hoang@gmail.com', N'customer123', N'0956789012', N'89 Nguyễn Đình Chiểu Quận Bình Thạnh TP.HCM', N'Customer');
INSERT INTO Orders (MaUser, NgayDat, TongTien, TrangThai, DiaChiGiao, SoDienThoai, GhiChu) VALUES
(2, '2026-05-10 09:15:00', 12580000, N'DaGiao', N'45 Lê Lợi Quận 3 TP.HCM', N'0912345678', N'Giao giờ hành chính'),
(3, '2026-05-12 14:30:00', 8590000, N'DaGiao', N'78 Trần Hưng Đạo Quận 5 TP.HCM', N'0923456789', N''),
(4, '2026-05-15 11:00:00', 22900000, N'DaGiao', N'12 Phạm Ngũ Lão Quận 1 TP.HCM', N'0934567890', N'Build PC gaming'),
(5, '2026-05-20 08:20:00', 15890000, N'DaGiao', N'89 Nguyễn Đình Chiểu Quận Bình Thạnh TP.HCM', N'0956789012', N''),
(6, '2026-05-28 13:40:00', 3190000, N'ChoXacNhan', N'23 Lý Tự Trọng Quận 1 TP.HCM', N'0989012345', N''),
(2, '2026-06-03 11:25:00', 5290000, N'DaGiao', N'45 Lê Lợi Quận 3 TP.HCM', N'0912345678', N''),
(3, '2026-06-08 10:30:00', 11290000, N'DaGiao', N'78 Trần Hưng Đạo Quận 5 TP.HCM', N'0923456789', N'');
INSERT INTO OrderDetails (MaOrder, MaProduct, SoLuong, DonGia) VALUES
(1, 2, 1, 4490000),
(1, 9, 2, 890000),
(1, 14, 1, 2190000),
(1, 19, 1, 1890000),
(2, 4, 1, 4190000),
(2, 10, 1, 1850000),
(2, 20, 1, 1590000),
(3, 11, 1, 8490000),
(3, 12, 1, 13490000),
(4, 3, 1, 7290000),
(4, 13, 1, 9490000),
(5, 21, 1, 3190000),
(6, 17, 1, 2190000),
(6, 9, 1, 890000),
(7, 6, 1, 3490000),
(7, 11, 1, 8490000),
(7, 16, 1, 4490000);
INSERT INTO Reviews (MaProduct, MaUser, DiemDanhGia, NoiDung) VALUES
(2, 2, 5, N'CPU i5-12400F chạy rất mượt, build PC gaming ổn định, giao hàng nhanh.'),
(2, 3, 4, N'Sản phẩm tốt, giá hợp lý. Tư vấn nhiệt tình.'),
(11, 4, 5, N'RTX 4060 chơi game 1080p max setting mượt, hàng chính hãng.'),
(11, 5, 5, N'Card đẹp, nhiệt độ thấp, đóng gói cẩn thận.'),
(9, 2, 4, N'RAM Kingston ổn định, XMP bật được ngay trên main ASUS.'),
(14, 3, 5, N'SSD Samsung 980 PRO tốc độ đọc ghi cực nhanh, đáng tiền.');
GO
SELECT COUNT(*) AS TotalCategories FROM Categories;
SELECT COUNT(*) AS TotalBrands FROM Brands;
SELECT COUNT(*) AS TotalProducts FROM Products;
SELECT COUNT(*) AS TotalImages FROM Images;
SELECT COUNT(*) AS TotalBanners FROM Banners;
SELECT COUNT(*) AS TotalUsers FROM Users;
SELECT COUNT(*) AS TotalOrders FROM Orders;
SELECT COUNT(*) AS TotalOrderDetails FROM OrderDetails;
GO