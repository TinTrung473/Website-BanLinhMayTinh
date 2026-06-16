USE WebsiteBanLinhKienMayTinh;
GO

-- Bảng đánh giá sản phẩm
IF NOT EXISTS (SELECT * FROM sys.tables WHERE name = 'Reviews')
BEGIN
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
END
GO

-- Cột trạng thái sản phẩm
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Products') AND name = 'TrangThai')
    ALTER TABLE Products ADD TrangThai NVARCHAR(20) NOT NULL DEFAULT N'Active';
GO

UPDATE Products SET TrangThai = N'Active' WHERE TrangThai IS NULL OR TrangThai = '';
GO

-- Cột thanh toán cho đơn hàng
IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'PhuongThucThanhToan')
    ALTER TABLE Orders ADD PhuongThucThanhToan NVARCHAR(50) NULL;
GO

IF NOT EXISTS (SELECT * FROM sys.columns WHERE object_id = OBJECT_ID('Orders') AND name = 'MaGiaoDich')
    ALTER TABLE Orders ADD MaGiaoDich NVARCHAR(100) NULL;
GO

-- Dữ liệu mẫu đánh giá
IF NOT EXISTS (SELECT 1 FROM Reviews)
BEGIN
    INSERT INTO Reviews (MaProduct, MaUser, DiemDanhGia, NoiDung) VALUES
    (2, 2, 5, N'CPU i5-12400F chạy rất mượt, build PC gaming ổn định, giao hàng nhanh.'),
    (2, 3, 4, N'Sản phẩm tốt, giá hợp lý. Tư vấn nhiệt tình.'),
    (11, 4, 5, N'RTX 4060 chơi game 1080p max setting mượt, hàng chính hãng.'),
    (11, 5, 5, N'Card đẹp, nhiệt độ thấp, đóng gói cẩn thận.'),
    (9, 2, 4, N'RAM Kingston ổn định, XMP bật được ngay trên main ASUS.'),
    (14, 3, 5, N'SSD Samsung 980 PRO tốc độ đọc ghi cực nhanh, đáng tiền.');
END
GO

PRINT N'Cập nhật database thành công!';
GO