-- ============================================================
-- FILE: AetherHubDbV2_Setup.sql
-- MÔ TẢ: Script tạo Database + Bảng + Dữ liệu mẫu
--         cho dự án LyThuyetWeb (KHA Sport)
-- CÁCH DÙNG: Mở SQL Server Management Studio (SSMS)
--            -> Kết nối vào (localdb)\MSSQLLocalDB
--            -> Mở file này -> Nhấn Execute (F5)
-- ============================================================

-- ============================
-- 1. TẠO DATABASE
-- ============================
IF NOT EXISTS (SELECT name FROM sys.databases WHERE name = N'AetherHubDbV2')
BEGIN
    CREATE DATABASE [AetherHubDbV2];
END
GO

USE [AetherHubDbV2];
GO

-- ============================
-- 2. TẠO CÁC BẢNG ASP.NET IDENTITY
-- ============================

-- AspNetRoles
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'AspNetRoles')
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] NVARCHAR(450) NOT NULL,
        [Name] NVARCHAR(256) NULL,
        [NormalizedName] NVARCHAR(256) NULL,
        [ConcurrencyStamp] NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
    CREATE UNIQUE NONCLUSTERED INDEX [RoleNameIndex] 
        ON [AspNetRoles]([NormalizedName]) WHERE [NormalizedName] IS NOT NULL;
END
GO

-- AspNetUsers
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'AspNetUsers')
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] NVARCHAR(450) NOT NULL,
        [UserName] NVARCHAR(256) NULL,
        [NormalizedUserName] NVARCHAR(256) NULL,
        [Email] NVARCHAR(256) NULL,
        [NormalizedEmail] NVARCHAR(256) NULL,
        [EmailConfirmed] BIT NOT NULL DEFAULT 0,
        [PasswordHash] NVARCHAR(MAX) NULL,
        [SecurityStamp] NVARCHAR(MAX) NULL,
        [ConcurrencyStamp] NVARCHAR(MAX) NULL,
        [PhoneNumber] NVARCHAR(MAX) NULL,
        [PhoneNumberConfirmed] BIT NOT NULL DEFAULT 0,
        [TwoFactorEnabled] BIT NOT NULL DEFAULT 0,
        [LockoutEnd] DATETIMEOFFSET NULL,
        [LockoutEnabled] BIT NOT NULL DEFAULT 0,
        [AccessFailedCount] INT NOT NULL DEFAULT 0,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
    CREATE NONCLUSTERED INDEX [EmailIndex] ON [AspNetUsers]([NormalizedEmail]);
    CREATE UNIQUE NONCLUSTERED INDEX [UserNameIndex] 
        ON [AspNetUsers]([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL;
END
GO

-- AspNetRoleClaims
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'AspNetRoleClaims')
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [RoleId] NVARCHAR(450) NOT NULL,
        [ClaimType] NVARCHAR(MAX) NULL,
        [ClaimValue] NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] 
            FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles]([Id]) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims]([RoleId]);
END
GO

-- AspNetUserClaims
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'AspNetUserClaims')
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [UserId] NVARCHAR(450) NOT NULL,
        [ClaimType] NVARCHAR(MAX) NULL,
        [ClaimValue] NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] 
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers]([Id]) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims]([UserId]);
END
GO

-- AspNetUserLogins
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'AspNetUserLogins')
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] NVARCHAR(450) NOT NULL,
        [ProviderKey] NVARCHAR(450) NOT NULL,
        [ProviderDisplayName] NVARCHAR(MAX) NULL,
        [UserId] NVARCHAR(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] 
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers]([Id]) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins]([UserId]);
END
GO

-- AspNetUserRoles
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'AspNetUserRoles')
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] NVARCHAR(450) NOT NULL,
        [RoleId] NVARCHAR(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] 
            FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] 
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers]([Id]) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles]([RoleId]);
END
GO

-- AspNetUserTokens
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'AspNetUserTokens')
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] NVARCHAR(450) NOT NULL,
        [LoginProvider] NVARCHAR(450) NOT NULL,
        [Name] NVARCHAR(450) NOT NULL,
        [Value] NVARCHAR(MAX) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] 
            FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers]([Id]) ON DELETE CASCADE
    );
END
GO

-- ============================
-- 3. TẠO CÁC BẢNG ỨNG DỤNG
-- ============================

-- Categories
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Categories')
BEGIN
    CREATE TABLE [Categories] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [Name] NVARCHAR(MAX) NOT NULL DEFAULT N'',
        CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
    );
END
GO

-- Products
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Products')
BEGIN
    CREATE TABLE [Products] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [Name] NVARCHAR(MAX) NOT NULL DEFAULT N'',
        [Price] DECIMAL(18, 2) NOT NULL,
        [Rating] FLOAT NOT NULL,
        [Description] NVARCHAR(MAX) NOT NULL DEFAULT N'',
        [ImagePath] NVARCHAR(MAX) NOT NULL DEFAULT N'',
        [StockStatus] NVARCHAR(MAX) NOT NULL DEFAULT N'InStock',
        [IsFeatured] BIT NOT NULL DEFAULT 0,
        [CategoryId] INT NOT NULL,
        CONSTRAINT [PK_Products] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Products_Categories_CategoryId] 
            FOREIGN KEY ([CategoryId]) REFERENCES [Categories]([Id]) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX [IX_Products_CategoryId] ON [Products]([CategoryId]);
END
GO

-- ProductImages
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'ProductImages')
BEGIN
    CREATE TABLE [ProductImages] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [ImagePath] NVARCHAR(MAX) NOT NULL DEFAULT N'',
        [DisplayOrder] INT NOT NULL DEFAULT 0,
        [ProductId] INT NOT NULL,
        CONSTRAINT [PK_ProductImages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ProductImages_Products_ProductId] 
            FOREIGN KEY ([ProductId]) REFERENCES [Products]([Id]) ON DELETE CASCADE
    );
    CREATE NONCLUSTERED INDEX [IX_ProductImages_ProductId] ON [ProductImages]([ProductId]);
END
GO

-- Orders
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'Orders')
BEGIN
    CREATE TABLE [Orders] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [UserId] NVARCHAR(MAX) NULL,
        [CustomerName] NVARCHAR(MAX) NOT NULL DEFAULT N'',
        [Phone] NVARCHAR(MAX) NOT NULL DEFAULT N'',
        [Address] NVARCHAR(MAX) NOT NULL DEFAULT N'',
        [OrderDate] DATETIME2 NOT NULL DEFAULT GETUTCDATE(),
        [TotalAmount] DECIMAL(18, 2) NOT NULL,
        [Status] NVARCHAR(MAX) NOT NULL DEFAULT N'Pending',
        CONSTRAINT [PK_Orders] PRIMARY KEY ([Id])
    );
END
GO

-- OrderDetails
IF NOT EXISTS (SELECT * FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_NAME = 'OrderDetails')
BEGIN
    CREATE TABLE [OrderDetails] (
        [Id] INT IDENTITY(1,1) NOT NULL,
        [OrderId] INT NOT NULL,
        [ProductId] INT NOT NULL,
        [Quantity] INT NOT NULL,
        [Price] DECIMAL(18, 2) NOT NULL,
        CONSTRAINT [PK_OrderDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_OrderDetails_Orders_OrderId] 
            FOREIGN KEY ([OrderId]) REFERENCES [Orders]([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_OrderDetails_Products_ProductId] 
            FOREIGN KEY ([ProductId]) REFERENCES [Products]([Id]) ON DELETE NO ACTION
    );
    CREATE NONCLUSTERED INDEX [IX_OrderDetails_OrderId] ON [OrderDetails]([OrderId]);
    CREATE NONCLUSTERED INDEX [IX_OrderDetails_ProductId] ON [OrderDetails]([ProductId]);
END
GO

-- ============================
-- 4. SEED DỮ LIỆU MẪU
-- ============================

-- 4.1 Seed Categories
IF NOT EXISTS (SELECT 1 FROM [Categories])
BEGIN
    SET IDENTITY_INSERT [Categories] ON;
    INSERT INTO [Categories] ([Id], [Name]) VALUES
        (1, N'Vợt cầu lông'),
        (2, N'Giày cầu lông'),
        (3, N'Phụ kiện & Áo');
    SET IDENTITY_INSERT [Categories] OFF;
END
GO

-- 4.2 Seed Products (10 sản phẩm KHA Sport)
IF NOT EXISTS (SELECT 1 FROM [Products])
BEGIN
    SET IDENTITY_INSERT [Products] ON;
    INSERT INTO [Products] ([Id], [Name], [CategoryId], [Price], [Rating], [Description], [ImagePath], [StockStatus], [IsFeatured]) VALUES
        (1,  N'Yonex Astrox 100 ZZ',        1, 4200000.00, 4.9, N'Vợt cầu lông cao cấp hỗ trợ tấn công mạnh mẽ với thân vợt siêu cứng và đầu vợt nặng, sự lựa chọn của các nhà vô địch.',            'yonex_astrox_100zz.png', 'InStock',    1),
        (2,  N'Victor Thruster Ryuga II',    1, 3500000.00, 4.7, N'Dòng vợt tấn công uy lực với công nghệ Free Core cải tiến tay cầm, giúp tạo ra những cú đập cầu cắm và nhanh.',                    'victor_ryuga.png',       'InStock',    1),
        (3,  N'Li-Ning Tectonic 9',          1, 3800000.00, 4.8, N'Sử dụng sợi carbon T1100G siêu đàn hồi, tối ưu hóa khả năng phản tạt và tấn công linh hoạt trên mọi góc sân.',                    'lining_tectonic9.png',   'InStock',    1),
        (4,  N'Yonex Power Cushion 65Z3',    2, 2900000.00, 4.9, N'Giày cầu lông huyền thoại tích hợp đệm Power Cushion+ hấp thụ chấn động cực tốt và tăng độ bám sân vượt trội.',                    'yonex_65z3.png',         'InStock',    1),
        (5,  N'Victor P9200II',              2, 2500000.00, 4.6, N'Độ bền bỉ tối đa và chống lật cổ chân hiệu quả với công nghệ đỡ gót đệm carbon thế hệ mới.',                                      'victor_p9200.png',       'LowStock',   0),
        (6,  N'Li-Ning Ranger VI',           2, 2200000.00, 4.5, N'Thiết kế trẻ trung, thông thoáng khí tốt và hỗ trợ di chuyển linh hoạt tối đa cho người chơi phong trào.',                         'lining_ranger.png',      'InStock',    0),
        (7,  N'Hộp Cầu Lông Yonex AS-50',   3,  450000.00, 4.8, N'Hộp 12 quả cầu lông vũ cao cấp chuẩn thi đấu quốc tế, độ bền cực cao và đường bay cực kỳ ổn định.',                               'yonex_as50.png',         'InStock',    0),
        (8,  N'Bao Vợt Yonex Pro Bag',       3, 1800000.00, 4.6, N'Túi đựng vợt cầu lông chuyên nghiệp với ngăn chống nhiệt bảo vệ vợt tối ưu và nhiều ngăn chứa đồ rộng rãi.',                      'yonex_pro_bag.png',      'LowStock',   0),
        (9,  N'Quấn Cán Yonex AC102EX',      3,   50000.00, 4.3, N'Quấn cán cao su cao cấp siêu bám tay, thấm hút mồ hôi hiệu quả và tăng cảm giác cầm vợt êm ái.',                                 'yonex_grip.png',         'OutOfStock', 0),
        (10, N'Áo Thun Cầu Lông Yonex',      3,  350000.00, 4.5, N'Áo thun thể thao cầu lông chất liệu cao cấp siêu thoáng mát, thấm hút mồ hôi nhanh và thiết kế năng động.',                      'yonex_shirt.png',        'InStock',    0);
    SET IDENTITY_INSERT [Products] OFF;
END
GO

-- 4.3 Seed Product Images (3 ảnh mỗi sản phẩm)
IF NOT EXISTS (SELECT 1 FROM [ProductImages])
BEGIN
    SET IDENTITY_INSERT [ProductImages] ON;
    INSERT INTO [ProductImages] ([Id], [ProductId], [ImagePath], [DisplayOrder]) VALUES
        -- Product 1: Yonex Astrox 100 ZZ
        (1,  1, 'yonex_astrox_100zz.png', 0),
        (2,  1, 'yonex_pro_bag.png',      1),
        (3,  1, 'yonex_as50.png',         2),
        -- Product 2: Victor Thruster Ryuga II
        (4,  2, 'victor_ryuga.png',       0),
        (5,  2, 'yonex_pro_bag.png',      1),
        (6,  2, 'yonex_as50.png',         2),
        -- Product 3: Li-Ning Tectonic 9
        (7,  3, 'lining_tectonic9.png',   0),
        (8,  3, 'yonex_pro_bag.png',      1),
        (9,  3, 'yonex_as50.png',         2),
        -- Product 4: Yonex Power Cushion 65Z3
        (10, 4, 'yonex_65z3.png',         0),
        (11, 4, 'yonex_pro_bag.png',      1),
        (12, 4, 'yonex_as50.png',         2),
        -- Product 5: Victor P9200II
        (13, 5, 'victor_p9200.png',       0),
        (14, 5, 'yonex_pro_bag.png',      1),
        (15, 5, 'yonex_as50.png',         2),
        -- Product 6: Li-Ning Ranger VI
        (16, 6, 'lining_ranger.png',      0),
        (17, 6, 'yonex_pro_bag.png',      1),
        (18, 6, 'yonex_as50.png',         2),
        -- Product 7: Hộp Cầu Lông Yonex AS-50
        (19, 7, 'yonex_as50.png',         0),
        (20, 7, 'yonex_pro_bag.png',      1),
        (21, 7, 'yonex_astrox_100zz.png', 2),
        -- Product 8: Bao Vợt Yonex Pro Bag
        (22, 8, 'yonex_pro_bag.png',      0),
        (23, 8, 'yonex_astrox_100zz.png', 1),
        (24, 8, 'yonex_as50.png',         2),
        -- Product 9: Quấn Cán Yonex AC102EX
        (25, 9, 'yonex_grip.png',         0),
        (26, 9, 'yonex_pro_bag.png',      1),
        (27, 9, 'yonex_astrox_100zz.png', 2),
        -- Product 10: Áo Thun Cầu Lông Yonex
        (28, 10, 'yonex_shirt.png',        0),
        (29, 10, 'yonex_astrox_100zz.png', 1),
        (30, 10, 'yonex_as50.png',         2);
    SET IDENTITY_INSERT [ProductImages] OFF;
END
GO

-- ============================
-- 5. SEED ROLES & USERS (Identity)
-- ============================

-- 5.1 Tạo Roles
IF NOT EXISTS (SELECT 1 FROM [AspNetRoles] WHERE [NormalizedName] = N'ADMIN')
BEGIN
    INSERT INTO [AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
    VALUES (NEWID(), N'Admin', N'ADMIN', NEWID());
END

IF NOT EXISTS (SELECT 1 FROM [AspNetRoles] WHERE [NormalizedName] = N'EMPLOYEE')
BEGIN
    INSERT INTO [AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
    VALUES (NEWID(), N'Employee', N'EMPLOYEE', NEWID());
END

IF NOT EXISTS (SELECT 1 FROM [AspNetRoles] WHERE [NormalizedName] = N'USER')
BEGIN
    INSERT INTO [AspNetRoles] ([Id], [Name], [NormalizedName], [ConcurrencyStamp])
    VALUES (NEWID(), N'User', N'USER', NEWID());
END
GO

-- ============================================================
-- LƯU Ý VỀ TÀI KHOẢN ĐĂNG NHẬP:
-- Vì password được hash bởi ASP.NET Identity khi chạy app,
-- nên KHÔNG THỂ insert trực tiếp user qua SQL.
-- 
-- Khi bạn của bạn chạy project (dotnet run), app sẽ
-- TỰ ĐỘNG tạo 2 tài khoản sau:
--
--   Admin:  admin@kha.com  /  Admin@123
--   User:   user@kha.com   /  User@123
--
-- (Xem code seed trong Program.cs)
-- ============================================================

PRINT N'';
PRINT N'============================================';
PRINT N'  ✅ SETUP HOÀN TẤT!';
PRINT N'  Database: AetherHubDbV2';
PRINT N'  - 3 Categories';
PRINT N'  - 10 Products';  
PRINT N'  - 30 Product Images';
PRINT N'  - 2 Roles (Admin, User)';
PRINT N'';
PRINT N'  👤 Tài khoản (tự tạo khi chạy app):';
PRINT N'  Admin: admin@kha.com / Admin@123';
PRINT N'  User:  user@kha.com  / User@123';
PRINT N'============================================';
GO
