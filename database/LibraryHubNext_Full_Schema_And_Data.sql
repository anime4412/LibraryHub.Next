-- =========================================================================
-- TRƯỜNG CAO ĐẲNG FPT POLYTECHNIC - KHOA CÔNG NGHỆ THÔNG TIN
-- ĐỒ ÁN MÔN HỌC: DỰ ÁN .NET 1 - LỚP SD22302 - NHÓM 3
-- ĐỀ TÀI: WEBSITE THƯ VIỆN TRỰC TUYẾN (LibraryHub.Next)
-- DATABASE: LibraryHubNext (Microsoft SQL Server 2019 / 2022 / LocalDB)
-- SCHEMA: Sinh tự động từ EF Core 10 Migrations (--idempotent, 45 bảng gồm __EFMigrationsHistory)
-- DỮ LIỆU MẪU: Idempotent - 8 danh mục, 32 đầu sách (ảnh WebP cục bộ), cấu hình mặc định
-- Ghi chú: Tài khoản đăng nhập (Admin / Thủ thư / Độc giả) & quyền RBAC được
--          tự động đồng bộ bởi InitialAccountSeeder khi chạy ứng dụng.
-- =========================================================================

IF DB_ID(N'LibraryHubNext') IS NULL
BEGIN
    CREATE DATABASE [LibraryHubNext];
END;
GO

USE [LibraryHubNext];
GO

SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

-- =========================================================================
-- PHẦN 1: CẤU TRÚC CSDL ĐẦY ĐỦ (EF CORE 10 MIGRATIONS - IDEMPOTENT)
-- =========================================================================
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] uniqueidentifier NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] uniqueidentifier NOT NULL,
        [AccountKind] int NOT NULL,
        [DisplayName] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [MustChangePassword] bit NOT NULL,
        [LastLoginAt] datetimeoffset NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Authors] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [DateOfBirth] date NULL,
        [Nationality] nvarchar(max) NULL,
        [Biography] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Authors] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [BookCommentLikes] (
        [Id] int NOT NULL IDENTITY,
        [BookCommentId] int NOT NULL,
        [ReaderId] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BookCommentLikes] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [BookComments] (
        [Id] int NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [ReaderId] int NOT NULL,
        [ParentCommentId] int NULL,
        [Content] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_BookComments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [BookFavorites] (
        [Id] int NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [ReaderId] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BookFavorites] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [BookRatings] (
        [Id] int NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [ReaderId] int NOT NULL,
        [Stars] int NOT NULL,
        [Review] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BookRatings] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_BookRating_Stars] CHECK ([Stars] BETWEEN 1 AND 5)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [BookViewHistories] (
        [Id] int NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [ReaderId] int NULL,
        [SessionId] nvarchar(max) NULL,
        [ViewedAt] datetimeoffset NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BookViewHistories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [BorrowReturns] (
        [Id] int NOT NULL IDENTITY,
        [BorrowDetailId] int NOT NULL,
        [Quantity] int NOT NULL,
        [Condition] int NOT NULL,
        [DamagePercent] decimal(5,2) NOT NULL,
        [ConditionNote] nvarchar(max) NULL,
        [ProcessedByAccountId] uniqueidentifier NOT NULL,
        [IdempotencyKey] nvarchar(450) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BorrowReturns] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Categories] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [CommentReports] (
        [Id] int NOT NULL IDENTITY,
        [ReporterId] int NOT NULL,
        [ReportedUserId] int NOT NULL,
        [BookCommentId] int NULL,
        [ProfileCommentId] int NULL,
        [Reason] nvarchar(max) NOT NULL,
        [Status] int NOT NULL,
        [ReviewedByAccountId] uniqueidentifier NULL,
        [Resolution] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_CommentReports] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_CommentReport_Target] CHECK (([BookCommentId] IS NOT NULL AND [ProfileCommentId] IS NULL) OR ([BookCommentId] IS NULL AND [ProfileCommentId] IS NOT NULL))
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [EmployeeStatusOptions] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(max) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        [DisplayOrder] int NOT NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_EmployeeStatusOptions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Fines] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(450) NOT NULL,
        [BorrowSlipId] int NOT NULL,
        [ReaderId] int NOT NULL,
        [Type] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [PaidAmount] decimal(18,2) NOT NULL,
        [Reason] nvarchar(max) NULL,
        [Status] int NOT NULL,
        [TransactionCode] nvarchar(max) NULL,
        [PaidAt] datetimeoffset NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Fines] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] int NOT NULL IDENTITY,
        [RecipientAccountId] uniqueidentifier NOT NULL,
        [Type] int NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [Link] nvarchar(max) NULL,
        [IsRead] bit NOT NULL,
        [ReadAt] datetimeoffset NULL,
        [CreatedByAccountId] uniqueidentifier NULL,
        [BroadcastGroupId] uniqueidentifier NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Permissions] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(450) NOT NULL,
        [DisplayName] nvarchar(max) NOT NULL,
        [GroupName] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Permissions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Positions] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        [SalaryAmount] decimal(18,2) NOT NULL,
        [AllowSalaryOverride] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Positions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [ProfileComments] (
        [Id] int NOT NULL IDENTITY,
        [ProfileOwnerId] int NOT NULL,
        [AuthorId] int NOT NULL,
        [Content] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_ProfileComments] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [ProfileTagPins] (
        [Id] int NOT NULL IDENTITY,
        [ProfileOwnerId] int NOT NULL,
        [AuthorId] int NOT NULL,
        [TagKeysJson] nvarchar(max) NOT NULL,
        [PresetMessageKey] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ProfileTagPins] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Publishers] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [Address] nvarchar(max) NULL,
        [Phone] nvarchar(max) NULL,
        [Email] nvarchar(max) NULL,
        [Website] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Publishers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [ReaderFeaturedBooks] (
        [Id] int NOT NULL IDENTITY,
        [ReaderId] int NOT NULL,
        [BookId] int NOT NULL,
        [DisplayOrder] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ReaderFeaturedBooks] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_FeaturedBook_Order] CHECK ([DisplayOrder] BETWEEN 1 AND 4)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Readers] (
        [Id] int NOT NULL IDENTITY,
        [UserAccountId] uniqueidentifier NOT NULL,
        [ReaderCode] nvarchar(450) NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [DateOfBirth] date NULL,
        [Phone] nvarchar(max) NULL,
        [Email] nvarchar(450) NOT NULL,
        [Address] nvarchar(max) NULL,
        [IdentityNumber] nvarchar(max) NULL,
        [RegisteredOn] date NOT NULL,
        [ExpiresOn] date NOT NULL,
        [LastLoginAt] datetimeoffset NULL,
        [ConsecutiveLoginDays] int NOT NULL,
        [LastStreakOn] date NULL,
        [AvatarPath] nvarchar(max) NULL,
        [CoverImagePath] nvarchar(max) NULL,
        [Bio] nvarchar(max) NULL,
        [ActiveBadge] nvarchar(max) NULL,
        [FullPageBackgroundPath] nvarchar(max) NULL,
        [CommentLockMode] int NOT NULL,
        [CommentBlockedUntil] datetimeoffset NULL,
        [MaxBorrowBooks] int NOT NULL,
        [Type] int NOT NULL,
        [Gender] int NOT NULL,
        [EmailConfirmed] bit NOT NULL,
        [ForcePasswordChange] bit NOT NULL,
        [IsNameSet] bit NOT NULL,
        [IsVerified] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Readers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [ReadingHistories] (
        [Id] int NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [ReaderId] int NOT NULL,
        [CurrentPage] int NOT NULL,
        [TotalPages] int NOT NULL,
        [LastReadAt] datetimeoffset NOT NULL,
        [StartedAt] datetimeoffset NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_ReadingHistories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Reservations] (
        [Id] int NOT NULL IDENTITY,
        [ReaderId] int NOT NULL,
        [BookId] int NOT NULL,
        [ReservedAt] datetimeoffset NOT NULL,
        [ExpiresAt] datetimeoffset NULL,
        [Status] int NOT NULL,
        [Note] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_Reservations] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [RolePermissions] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] int NOT NULL,
        [PermissionId] int NOT NULL,
        [Effect] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_RolePermissions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [SecurityRoles] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(450) NOT NULL,
        [Name] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        [IsSystem] bit NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_SecurityRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Shelves] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(max) NOT NULL,
        [LocationCode] nvarchar(max) NULL,
        [Name] nvarchar(max) NOT NULL,
        [Area] nvarchar(max) NULL,
        [Description] nvarchar(max) NULL,
        [Capacity] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Shelves] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [StaffAccounts] (
        [Id] int NOT NULL IDENTITY,
        [UserAccountId] uniqueidentifier NOT NULL,
        [EmployeeId] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_StaffAccounts] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [SupportTickets] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(450) NOT NULL,
        [ReaderId] int NOT NULL,
        [AssignedStaffAccountId] uniqueidentifier NULL,
        [Subject] nvarchar(max) NOT NULL,
        [Status] int NOT NULL,
        [LastMessageAt] datetimeoffset NOT NULL,
        [UnreadByReader] bit NOT NULL,
        [UnreadByStaff] bit NOT NULL,
        [ClosedAt] datetimeoffset NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SupportTickets] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [SystemSettings] (
        [Id] int NOT NULL IDENTITY,
        [MaxExtensionDays] int NOT NULL,
        [MaxExtensionCount] int NOT NULL,
        [LateFeePerDay] decimal(18,2) NOT NULL,
        [MaxBorrowBooks] int NOT NULL,
        [BorrowPeriodDays] int NOT NULL,
        [PickupWindowDays] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SystemSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [UserPermissions] (
        [Id] int NOT NULL IDENTITY,
        [EmployeeId] int NOT NULL,
        [PermissionId] int NOT NULL,
        [Effect] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_UserPermissions] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] uniqueidentifier NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] uniqueidentifier NOT NULL,
        [RoleId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] uniqueidentifier NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [FineDetails] (
        [Id] int NOT NULL IDENTITY,
        [FineId] int NOT NULL,
        [BookId] int NOT NULL,
        [BorrowDetailId] int NULL,
        [Type] int NOT NULL,
        [Amount] decimal(18,2) NOT NULL,
        [Reason] nvarchar(max) NULL,
        [DamagePercent] decimal(5,2) NULL,
        [BookPrice] decimal(18,2) NOT NULL,
        [LateDays] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_FineDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_FineDetails_Fines_FineId] FOREIGN KEY ([FineId]) REFERENCES [Fines] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Employees] (
        [Id] int NOT NULL IDENTITY,
        [EmployeeCode] nvarchar(450) NOT NULL,
        [FullName] nvarchar(max) NOT NULL,
        [Email] nvarchar(450) NOT NULL,
        [Phone] nvarchar(max) NOT NULL,
        [Address] nvarchar(max) NOT NULL,
        [NationalId] nvarchar(450) NOT NULL,
        [Gender] int NOT NULL,
        [DateOfBirth] date NOT NULL,
        [HiredOn] date NOT NULL,
        [PositionId] int NOT NULL,
        [Salary] decimal(18,2) NOT NULL,
        [Status] int NOT NULL,
        [StatusOptionId] int NULL,
        [LeaveReason] nvarchar(max) NULL,
        [LeaveStartedOn] date NULL,
        [UnexcusedDays] int NOT NULL,
        [LastUnexcusedOn] date NULL,
        [RoleId] int NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Employees] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Employees_Positions_PositionId] FOREIGN KEY ([PositionId]) REFERENCES [Positions] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [BorrowSlips] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(450) NOT NULL,
        [ReaderId] int NOT NULL,
        [TotalBooks] int NOT NULL,
        [RequestedAt] datetimeoffset NOT NULL,
        [BorrowedAt] datetimeoffset NULL,
        [DueAt] datetimeoffset NULL,
        [ReturnedAt] datetimeoffset NULL,
        [PickupExpiresAt] datetimeoffset NULL,
        [Note] nvarchar(max) NULL,
        [CreatedByAccountId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        [IdempotencyKey] nvarchar(450) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BorrowSlips] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_BorrowSlips_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [Books] (
        [Id] int NOT NULL IDENTITY,
        [Isbn] nvarchar(450) NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Description] nvarchar(max) NULL,
        [Edition] nvarchar(max) NULL,
        [Keywords] nvarchar(max) NULL,
        [PublicationYear] int NOT NULL,
        [CreatedBy] nvarchar(max) NULL,
        [PageCount] int NOT NULL,
        [Language] nvarchar(max) NULL,
        [LastBorrowedAt] datetimeoffset NULL,
        [Price] decimal(18,2) NOT NULL,
        [TotalQuantity] int NOT NULL,
        [AvailableQuantity] int NOT NULL,
        [MinimumAge] int NOT NULL,
        [CoverImagePath] nvarchar(max) NULL,
        [Status] int NOT NULL,
        [ViewCount] bigint NOT NULL,
        [CategoryId] int NOT NULL,
        [AuthorId] int NOT NULL,
        [PublisherId] int NOT NULL,
        [ShelfId] int NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        [IsDeleted] bit NOT NULL,
        [DeletedAt] datetimeoffset NULL,
        CONSTRAINT [PK_Books] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Book_Price] CHECK ([Price] >= 0),
        CONSTRAINT [CK_Book_Quantity] CHECK ([TotalQuantity] >= 0 AND [AvailableQuantity] >= 0 AND [AvailableQuantity] <= [TotalQuantity]),
        CONSTRAINT [FK_Books_Authors_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [Authors] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Books_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Books_Publishers_PublisherId] FOREIGN KEY ([PublisherId]) REFERENCES [Publishers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Books_Shelves_ShelfId] FOREIGN KEY ([ShelfId]) REFERENCES [Shelves] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [SupportMessages] (
        [Id] int NOT NULL IDENTITY,
        [SupportTicketId] int NOT NULL,
        [SenderType] int NOT NULL,
        [SenderAccountId] uniqueidentifier NULL,
        [Content] nvarchar(max) NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_SupportMessages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_SupportMessages_SupportTickets_SupportTicketId] FOREIGN KEY ([SupportTicketId]) REFERENCES [SupportTickets] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE TABLE [BorrowDetails] (
        [Id] int NOT NULL IDENTITY,
        [BorrowSlipId] int NOT NULL,
        [BookId] int NOT NULL,
        [Quantity] int NOT NULL,
        [ReturnedQuantity] int NOT NULL,
        [BorrowPrice] decimal(18,2) NOT NULL,
        [ConditionBefore] nvarchar(max) NULL,
        [Note] nvarchar(max) NULL,
        [ExtensionCount] int NOT NULL,
        [DueAt] datetimeoffset NULL,
        [RequestedExtensionDays] int NULL,
        [ExtensionReason] nvarchar(max) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_BorrowDetails] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_BorrowDetail_Quantity] CHECK ([Quantity] > 0 AND [ReturnedQuantity] >= 0 AND [ReturnedQuantity] <= [Quantity]),
        CONSTRAINT [FK_BorrowDetails_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BorrowDetails_BorrowSlips_BorrowSlipId] FOREIGN KEY ([BorrowSlipId]) REFERENCES [BorrowSlips] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BookCommentLikes_BookCommentId_ReaderId] ON [BookCommentLikes] ([BookCommentId], [ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BookFavorites_BookId_ReaderId] ON [BookFavorites] ([BookId], [ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BookRatings_BookId_ReaderId] ON [BookRatings] ([BookId], [ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Books_AuthorId] ON [Books] ([AuthorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Books_CategoryId] ON [Books] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Books_Isbn] ON [Books] ([Isbn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Books_PublisherId] ON [Books] ([PublisherId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Books_ShelfId] ON [Books] ([ShelfId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BorrowDetails_BookId] ON [BorrowDetails] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BorrowDetails_BorrowSlipId_BookId] ON [BorrowDetails] ([BorrowSlipId], [BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BorrowReturns_IdempotencyKey_BorrowDetailId] ON [BorrowReturns] ([IdempotencyKey], [BorrowDetailId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BorrowSlips_Code] ON [BorrowSlips] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BorrowSlips_IdempotencyKey] ON [BorrowSlips] ([IdempotencyKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_BorrowSlips_ReaderId] ON [BorrowSlips] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Employees_Email] ON [Employees] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Employees_EmployeeCode] ON [Employees] ([EmployeeCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Employees_NationalId] ON [Employees] ([NationalId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Employees_PositionId] ON [Employees] ([PositionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_FineDetails_FineId] ON [FineDetails] ([FineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Fines_Code] ON [Fines] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_RecipientAccountId_IsRead_CreatedAt] ON [Notifications] ([RecipientAccountId], [IsRead], [CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Permissions_Code] ON [Permissions] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Positions_Code] ON [Positions] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReaderFeaturedBooks_ReaderId_BookId] ON [ReaderFeaturedBooks] ([ReaderId], [BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReaderFeaturedBooks_ReaderId_DisplayOrder] ON [ReaderFeaturedBooks] ([ReaderId], [DisplayOrder]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Readers_Email] ON [Readers] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Readers_ReaderCode] ON [Readers] ([ReaderCode]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Readers_UserAccountId] ON [Readers] ([UserAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReadingHistories_BookId_ReaderId] ON [ReadingHistories] ([BookId], [ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Reservations_ReaderId_BookId_Status] ON [Reservations] ([ReaderId], [BookId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_RolePermissions_RoleId_PermissionId] ON [RolePermissions] ([RoleId], [PermissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SecurityRoles_Code] ON [SecurityRoles] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StaffAccounts_EmployeeId] ON [StaffAccounts] ([EmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StaffAccounts_UserAccountId] ON [StaffAccounts] ([UserAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_SupportMessages_SupportTicketId] ON [SupportMessages] ([SupportTicketId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_SupportTickets_Code] ON [SupportTickets] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_UserPermissions_EmployeeId_PermissionId] ON [UserPermissions] ([EmployeeId], [PermissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730131754_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260730131754_InitialCreate', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_UserPermissions_PermissionId] ON [UserPermissions] ([PermissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_SupportTickets_AssignedStaffAccountId] ON [SupportTickets] ([AssignedStaffAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_SupportTickets_ReaderId] ON [SupportTickets] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_SupportMessages_SenderAccountId] ON [SupportMessages] ([SenderAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_RolePermissions_PermissionId] ON [RolePermissions] ([PermissionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_Reservations_BookId] ON [Reservations] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_ReadingHistories_ReaderId] ON [ReadingHistories] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_ReaderFeaturedBooks_BookId] ON [ReaderFeaturedBooks] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_ProfileTagPins_AuthorId] ON [ProfileTagPins] ([AuthorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_ProfileTagPins_ProfileOwnerId] ON [ProfileTagPins] ([ProfileOwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_ProfileComments_AuthorId] ON [ProfileComments] ([AuthorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_ProfileComments_ProfileOwnerId] ON [ProfileComments] ([ProfileOwnerId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_Notifications_CreatedByAccountId] ON [Notifications] ([CreatedByAccountId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_Fines_BorrowSlipId] ON [Fines] ([BorrowSlipId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_Fines_ReaderId] ON [Fines] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_FineDetails_BookId] ON [FineDetails] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_FineDetails_BorrowDetailId] ON [FineDetails] ([BorrowDetailId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_Employees_RoleId] ON [Employees] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_Employees_StatusOptionId] ON [Employees] ([StatusOptionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_CommentReports_BookCommentId] ON [CommentReports] ([BookCommentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_CommentReports_ProfileCommentId] ON [CommentReports] ([ProfileCommentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_CommentReports_ReportedUserId] ON [CommentReports] ([ReportedUserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_CommentReports_ReporterId] ON [CommentReports] ([ReporterId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_BorrowReturns_BorrowDetailId] ON [BorrowReturns] ([BorrowDetailId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_BookViewHistories_BookId] ON [BookViewHistories] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_BookViewHistories_ReaderId] ON [BookViewHistories] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_BookRatings_ReaderId] ON [BookRatings] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_BookFavorites_ReaderId] ON [BookFavorites] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_BookComments_BookId] ON [BookComments] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_BookComments_ParentCommentId] ON [BookComments] ([ParentCommentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_BookComments_ReaderId] ON [BookComments] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    CREATE INDEX [IX_BookCommentLikes_ReaderId] ON [BookCommentLikes] ([ReaderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookCommentLikes] ADD CONSTRAINT [FK_BookCommentLikes_BookComments_BookCommentId] FOREIGN KEY ([BookCommentId]) REFERENCES [BookComments] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookCommentLikes] ADD CONSTRAINT [FK_BookCommentLikes_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookComments] ADD CONSTRAINT [FK_BookComments_BookComments_ParentCommentId] FOREIGN KEY ([ParentCommentId]) REFERENCES [BookComments] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookComments] ADD CONSTRAINT [FK_BookComments_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookComments] ADD CONSTRAINT [FK_BookComments_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookFavorites] ADD CONSTRAINT [FK_BookFavorites_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookFavorites] ADD CONSTRAINT [FK_BookFavorites_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookRatings] ADD CONSTRAINT [FK_BookRatings_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookRatings] ADD CONSTRAINT [FK_BookRatings_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookViewHistories] ADD CONSTRAINT [FK_BookViewHistories_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BookViewHistories] ADD CONSTRAINT [FK_BookViewHistories_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [BorrowReturns] ADD CONSTRAINT [FK_BorrowReturns_BorrowDetails_BorrowDetailId] FOREIGN KEY ([BorrowDetailId]) REFERENCES [BorrowDetails] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [CommentReports] ADD CONSTRAINT [FK_CommentReports_BookComments_BookCommentId] FOREIGN KEY ([BookCommentId]) REFERENCES [BookComments] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [CommentReports] ADD CONSTRAINT [FK_CommentReports_ProfileComments_ProfileCommentId] FOREIGN KEY ([ProfileCommentId]) REFERENCES [ProfileComments] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [CommentReports] ADD CONSTRAINT [FK_CommentReports_Readers_ReportedUserId] FOREIGN KEY ([ReportedUserId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [CommentReports] ADD CONSTRAINT [FK_CommentReports_Readers_ReporterId] FOREIGN KEY ([ReporterId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [Employees] ADD CONSTRAINT [FK_Employees_EmployeeStatusOptions_StatusOptionId] FOREIGN KEY ([StatusOptionId]) REFERENCES [EmployeeStatusOptions] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [Employees] ADD CONSTRAINT [FK_Employees_SecurityRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [SecurityRoles] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [FineDetails] ADD CONSTRAINT [FK_FineDetails_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [FineDetails] ADD CONSTRAINT [FK_FineDetails_BorrowDetails_BorrowDetailId] FOREIGN KEY ([BorrowDetailId]) REFERENCES [BorrowDetails] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [Fines] ADD CONSTRAINT [FK_Fines_BorrowSlips_BorrowSlipId] FOREIGN KEY ([BorrowSlipId]) REFERENCES [BorrowSlips] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [Fines] ADD CONSTRAINT [FK_Fines_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [Notifications] ADD CONSTRAINT [FK_Notifications_AspNetUsers_CreatedByAccountId] FOREIGN KEY ([CreatedByAccountId]) REFERENCES [AspNetUsers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [Notifications] ADD CONSTRAINT [FK_Notifications_AspNetUsers_RecipientAccountId] FOREIGN KEY ([RecipientAccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [ProfileComments] ADD CONSTRAINT [FK_ProfileComments_Readers_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [ProfileComments] ADD CONSTRAINT [FK_ProfileComments_Readers_ProfileOwnerId] FOREIGN KEY ([ProfileOwnerId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [ProfileTagPins] ADD CONSTRAINT [FK_ProfileTagPins_Readers_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [ProfileTagPins] ADD CONSTRAINT [FK_ProfileTagPins_Readers_ProfileOwnerId] FOREIGN KEY ([ProfileOwnerId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [ReaderFeaturedBooks] ADD CONSTRAINT [FK_ReaderFeaturedBooks_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [ReaderFeaturedBooks] ADD CONSTRAINT [FK_ReaderFeaturedBooks_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [ReadingHistories] ADD CONSTRAINT [FK_ReadingHistories_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [ReadingHistories] ADD CONSTRAINT [FK_ReadingHistories_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [Reservations] ADD CONSTRAINT [FK_Reservations_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [Reservations] ADD CONSTRAINT [FK_Reservations_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [RolePermissions] ADD CONSTRAINT [FK_RolePermissions_Permissions_PermissionId] FOREIGN KEY ([PermissionId]) REFERENCES [Permissions] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [RolePermissions] ADD CONSTRAINT [FK_RolePermissions_SecurityRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [SecurityRoles] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [StaffAccounts] ADD CONSTRAINT [FK_StaffAccounts_AspNetUsers_UserAccountId] FOREIGN KEY ([UserAccountId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [StaffAccounts] ADD CONSTRAINT [FK_StaffAccounts_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [SupportMessages] ADD CONSTRAINT [FK_SupportMessages_AspNetUsers_SenderAccountId] FOREIGN KEY ([SenderAccountId]) REFERENCES [AspNetUsers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [SupportTickets] ADD CONSTRAINT [FK_SupportTickets_AspNetUsers_AssignedStaffAccountId] FOREIGN KEY ([AssignedStaffAccountId]) REFERENCES [AspNetUsers] ([Id]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [SupportTickets] ADD CONSTRAINT [FK_SupportTickets_Readers_ReaderId] FOREIGN KEY ([ReaderId]) REFERENCES [Readers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [UserPermissions] ADD CONSTRAINT [FK_UserPermissions_Employees_EmployeeId] FOREIGN KEY ([EmployeeId]) REFERENCES [Employees] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    ALTER TABLE [UserPermissions] ADD CONSTRAINT [FK_UserPermissions_Permissions_PermissionId] FOREIGN KEY ([PermissionId]) REFERENCES [Permissions] ([Id]) ON DELETE CASCADE;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730141111_AddDomainRelationships'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260730141111_AddDomainRelationships', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730161322_AddReturnReplaySnapshot'
)
BEGIN
    ALTER TABLE [BorrowReturns] ADD [FineAmount] decimal(18,2) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730161322_AddReturnReplaySnapshot'
)
BEGIN
    ALTER TABLE [BorrowReturns] ADD [FineId] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730161322_AddReturnReplaySnapshot'
)
BEGIN
    ALTER TABLE [BorrowReturns] ADD [ResultSlipId] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730161322_AddReturnReplaySnapshot'
)
BEGIN
    ALTER TABLE [BorrowReturns] ADD [ResultStatus] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730161322_AddReturnReplaySnapshot'
)
BEGIN
    EXEC(N'UPDATE [br]
    SET [ResultSlipId] = [bd].[BorrowSlipId],
        [ResultStatus] = [bs].[Status],
        [FineId] = [f].[Id],
        [FineAmount] = COALESCE([f].[Amount], 0)
    FROM [BorrowReturns] AS [br]
    INNER JOIN [BorrowDetails] AS [bd] ON [bd].[Id] = [br].[BorrowDetailId]
    INNER JOIN [BorrowSlips] AS [bs] ON [bs].[Id] = [bd].[BorrowSlipId]
    OUTER APPLY
    (
        SELECT TOP (1) [candidate].[Id], [candidate].[Amount]
        FROM [Fines] AS [candidate]
        WHERE [candidate].[BorrowSlipId] = [bd].[BorrowSlipId]
        ORDER BY [candidate].[CreatedAt] DESC, [candidate].[Id] DESC
    ) AS [f];');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260730161322_AddReturnReplaySnapshot'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260730161322_AddReturnReplaySnapshot', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Notifications] ADD [CorrelationKey] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [LastLifecycleOperationKey] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [RecallDeadline] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [RecallRequestedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [RestoreReason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [RestoredAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [RestoredByAccountId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [SuspendedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [SuspendedByAccountId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [SuspensionReason] nvarchar(500) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    ALTER TABLE [Books] ADD [SuspensionType] int NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    EXEC(N'UPDATE [Books]
    SET [Status] = 5,
        [SuspensionType] = 0,
        [SuspensionReason] = N''Chuyển đổi an toàn từ bản ghi xóa mềm trước khi áp dụng vòng đời hai giai đoạn.'',
        [SuspendedAt] = COALESCE([DeletedAt], SYSUTCDATETIME()),
        [IsDeleted] = 0,
        [DeletedAt] = NULL
    WHERE [IsDeleted] = 1;');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Notifications_RecipientAccountId_Type_CorrelationKey] ON [Notifications] ([RecipientAccountId], [Type], [CorrelationKey]) WHERE [CorrelationKey] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260801042438_BookServiceLifecycle'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260801042438_BookServiceLifecycle', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116121506_AddCategoryImagePath'
)
BEGIN
    ALTER TABLE [Categories] ADD [ImagePath] nvarchar(2048) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261116121506_AddCategoryImagePath'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261116121506_AddCategoryImagePath', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127120708_AddAuditLogsAndFineTransferTracking'
)
BEGIN
    ALTER TABLE [Fines] ADD [PendingTransferAmount] decimal(18,2) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127120708_AddAuditLogsAndFineTransferTracking'
)
BEGIN
    ALTER TABLE [Fines] ADD [PendingTransferSubmittedAt] datetimeoffset NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127120708_AddAuditLogsAndFineTransferTracking'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] int NOT NULL IDENTITY,
        [ActorAccountId] uniqueidentifier NOT NULL,
        [ActorName] nvarchar(160) NOT NULL,
        [Action] nvarchar(80) NOT NULL,
        [EntityType] nvarchar(60) NOT NULL,
        [EntityId] nvarchar(64) NULL,
        [Summary] nvarchar(500) NULL,
        [BeforeJson] nvarchar(max) NULL,
        [AfterJson] nvarchar(max) NULL,
        [IpAddress] nvarchar(64) NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127120708_AddAuditLogsAndFineTransferTracking'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_Action] ON [AuditLogs] ([Action]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127120708_AddAuditLogsAndFineTransferTracking'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_CreatedAt] ON [AuditLogs] ([CreatedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127120708_AddAuditLogsAndFineTransferTracking'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_EntityType_EntityId] ON [AuditLogs] ([EntityType], [EntityId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261127120708_AddAuditLogsAndFineTransferTracking'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261127120708_AddAuditLogsAndFineTransferTracking', N'10.0.9');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    ALTER TABLE [SystemSettings] ADD [DueSoonReminderHours] int NOT NULL DEFAULT 48;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    ALTER TABLE [SystemSettings] ADD [EnableAutoEmailReminders] bit NOT NULL DEFAULT CAST(1 AS bit);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    ALTER TABLE [SystemSettings] ADD [OverdueReminderIntervalDays] int NOT NULL DEFAULT 3;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    CREATE TABLE [EmailDispatchLogs] (
        [Id] int NOT NULL IDENTITY,
        [RecipientEmail] nvarchar(256) NOT NULL,
        [RecipientName] nvarchar(160) NULL,
        [TemplateKind] int NOT NULL,
        [BorrowSlipId] int NULL,
        [FineId] int NULL,
        [DeduplicationKey] nvarchar(160) NOT NULL,
        [Subject] nvarchar(250) NOT NULL,
        [BodyPreview] nvarchar(2000) NULL,
        [Status] int NOT NULL,
        [ErrorMessage] nvarchar(400) NULL,
        [SentAt] datetimeoffset NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_EmailDispatchLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    CREATE TABLE [PaymentWebhookLogs] (
        [Id] int NOT NULL IDENTITY,
        [Provider] nvarchar(40) NOT NULL,
        [ExternalTransactionId] nvarchar(120) NOT NULL,
        [ReferenceCode] nvarchar(80) NULL,
        [AccountNumber] nvarchar(64) NULL,
        [Amount] decimal(18,2) NOT NULL,
        [TransferContent] nvarchar(500) NULL,
        [MatchedFineId] int NULL,
        [MatchedFineCode] nvarchar(64) NULL,
        [Status] int NOT NULL,
        [Note] nvarchar(500) NULL,
        [ProcessedAt] datetimeoffset NOT NULL,
        [CreatedAt] datetimeoffset NOT NULL,
        [UpdatedAt] datetimeoffset NOT NULL,
        [RowVersion] rowversion NOT NULL,
        CONSTRAINT [PK_PaymentWebhookLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    CREATE INDEX [IX_EmailDispatchLogs_BorrowSlipId] ON [EmailDispatchLogs] ([BorrowSlipId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    CREATE UNIQUE INDEX [IX_EmailDispatchLogs_DeduplicationKey] ON [EmailDispatchLogs] ([DeduplicationKey]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    CREATE INDEX [IX_EmailDispatchLogs_SentAt] ON [EmailDispatchLogs] ([SentAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    CREATE INDEX [IX_PaymentWebhookLogs_MatchedFineId] ON [PaymentWebhookLogs] ([MatchedFineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    CREATE INDEX [IX_PaymentWebhookLogs_ProcessedAt] ON [PaymentWebhookLogs] ([ProcessedAt]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PaymentWebhookLogs_Provider_ExternalTransactionId] ON [PaymentWebhookLogs] ([Provider], [ExternalTransactionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261128055207_AddPaymentWebhookAndEmailReminderLogs'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261128055207_AddPaymentWebhookAndEmailReminderLogs', N'10.0.9');
END;

COMMIT;
GO

GO

-- =========================================================================
-- PHẦN 2: DỮ LIỆU CẤU HÌNH & DANH MỤC MẪU (IDEMPOTENT)
-- =========================================================================
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRANSACTION;

DECLARE @Now datetimeoffset = SYSDATETIMEOFFSET();

-- 1. Cấu hình hệ thống mặc định
IF NOT EXISTS (SELECT 1 FROM [SystemSettings])
BEGIN
    INSERT INTO [SystemSettings]
        ([MaxExtensionDays], [MaxExtensionCount], [LateFeePerDay], [MaxBorrowBooks], [BorrowPeriodDays], [PickupWindowDays],
         [EnableAutoEmailReminders], [DueSoonReminderHours], [OverdueReminderIntervalDays], [CreatedAt], [UpdatedAt])
    VALUES
        (7, 1, 5000.00, 10, 14, 3, 1, 48, 3, @Now, @Now);
END;

-- 2. Danh mục trạng thái nhân viên
IF NOT EXISTS (SELECT 1 FROM [EmployeeStatusOptions] WHERE [Code] = N'DEMO-WORKING')
    INSERT INTO [EmployeeStatusOptions] ([Code], [Name], [Description], [DisplayOrder], [Status], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-WORKING', N'Đang làm việc', N'Nhân viên đang làm việc bình thường.', 10, 0, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [EmployeeStatusOptions] WHERE [Code] = N'DEMO-LEAVE')
    INSERT INTO [EmployeeStatusOptions] ([Code], [Name], [Description], [DisplayOrder], [Status], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-LEAVE', N'Nghỉ phép', N'Nhân viên đang trong kỳ nghỉ đã được duyệt.', 20, 0, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [EmployeeStatusOptions] WHERE [Code] = N'DEMO-SUSPENDED')
    INSERT INTO [EmployeeStatusOptions] ([Code], [Name], [Description], [DisplayOrder], [Status], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-SUSPENDED', N'Tạm đình chỉ', N'Tạm ngừng quyền xử lý nghiệp vụ.', 30, 1, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [EmployeeStatusOptions] WHERE [Code] = N'DEMO-RESIGNED')
    INSERT INTO [EmployeeStatusOptions] ([Code], [Name], [Description], [DisplayOrder], [Status], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-RESIGNED', N'Đã nghỉ việc', N'Hồ sơ nhân viên đã kết thúc công tác.', 40, 2, 0, @Now, @Now);

-- 3. Thể loại sách (8 danh mục kèm ảnh cục bộ)
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Name] = N'Khoa học tự nhiên' AND [IsDeleted] = 0)
    INSERT INTO [Categories] ([Name], [Description], [ImagePath], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Khoa học tự nhiên', N'Sinh học, vật lý và các chủ đề khoa học phổ thông.', N'/uploads/categories/khoa-hoc-tu-nhien.webp', 0, @Now, @Now);
ELSE
    UPDATE [Categories] SET [ImagePath] = COALESCE(NULLIF([ImagePath], N''), N'/uploads/categories/khoa-hoc-tu-nhien.webp'), [UpdatedAt] = @Now WHERE [Name] = N'Khoa học tự nhiên' AND [IsDeleted] = 0;
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0)
    INSERT INTO [Categories] ([Name], [Description], [ImagePath], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Khoa học viễn tưởng', N'Tiểu thuyết khám phá công nghệ, không gian và xã hội tương lai.', N'/uploads/categories/khoa-hoc-vien-tuong.webp', 0, @Now, @Now);
ELSE
    UPDATE [Categories] SET [ImagePath] = COALESCE(NULLIF([ImagePath], N''), N'/uploads/categories/khoa-hoc-vien-tuong.webp'), [UpdatedAt] = @Now WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0;
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Name] = N'Lập trình & bảo mật' AND [IsDeleted] = 0)
    INSERT INTO [Categories] ([Name], [Description], [ImagePath], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Lập trình & bảo mật', N'Lập trình, kiến trúc máy tính, lịch sử hacker và an toàn thông tin.', N'/uploads/categories/lap-trinh-bao-mat.webp', 0, @Now, @Now);
ELSE
    UPDATE [Categories] SET [ImagePath] = COALESCE(NULLIF([ImagePath], N''), N'/uploads/categories/lap-trinh-bao-mat.webp'), [UpdatedAt] = @Now WHERE [Name] = N'Lập trình & bảo mật' AND [IsDeleted] = 0;
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Name] = N'Phát triển bản thân' AND [IsDeleted] = 0)
    INSERT INTO [Categories] ([Name], [Description], [ImagePath], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Phát triển bản thân', N'Thói quen, năng suất và tư duy phát triển bền vững.', N'/uploads/categories/phat-trien-ban-than.webp', 0, @Now, @Now);
ELSE
    UPDATE [Categories] SET [ImagePath] = COALESCE(NULLIF([ImagePath], N''), N'/uploads/categories/phat-trien-ban-than.webp'), [UpdatedAt] = @Now WHERE [Name] = N'Phát triển bản thân' AND [IsDeleted] = 0;
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Name] = N'Tâm lý & chữa lành' AND [IsDeleted] = 0)
    INSERT INTO [Categories] ([Name], [Description], [ImagePath], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Tâm lý & chữa lành', N'Sách về nhận thức, cảm xúc và hành trình hồi phục.', N'/uploads/categories/tam-ly-chua-lanh.webp', 0, @Now, @Now);
ELSE
    UPDATE [Categories] SET [ImagePath] = COALESCE(NULLIF([ImagePath], N''), N'/uploads/categories/tam-ly-chua-lanh.webp'), [UpdatedAt] = @Now WHERE [Name] = N'Tâm lý & chữa lành' AND [IsDeleted] = 0;
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Name] = N'Tiểu thuyết đương đại' AND [IsDeleted] = 0)
    INSERT INTO [Categories] ([Name], [Description], [ImagePath], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Tiểu thuyết đương đại', N'Tác phẩm hư cấu hiện đại dành cho bạn đọc trẻ và trưởng thành.', N'/uploads/categories/tieu-thuyet-duong-dai.webp', 0, @Now, @Now);
ELSE
    UPDATE [Categories] SET [ImagePath] = COALESCE(NULLIF([ImagePath], N''), N'/uploads/categories/tieu-thuyet-duong-dai.webp'), [UpdatedAt] = @Now WHERE [Name] = N'Tiểu thuyết đương đại' AND [IsDeleted] = 0;
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Name] = N'Toán & khoa học máy tính' AND [IsDeleted] = 0)
    INSERT INTO [Categories] ([Name], [Description], [ImagePath], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Toán & khoa học máy tính', N'Toán rời rạc, thuật toán và nền tảng khoa học máy tính.', N'/uploads/categories/toan-khoa-hoc-may-tinh.webp', 0, @Now, @Now);
ELSE
    UPDATE [Categories] SET [ImagePath] = COALESCE(NULLIF([ImagePath], N''), N'/uploads/categories/toan-khoa-hoc-may-tinh.webp'), [UpdatedAt] = @Now WHERE [Name] = N'Toán & khoa học máy tính' AND [IsDeleted] = 0;
IF NOT EXISTS (SELECT 1 FROM [Categories] WHERE [Name] = N'Văn học kinh điển' AND [IsDeleted] = 0)
    INSERT INTO [Categories] ([Name], [Description], [ImagePath], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Văn học kinh điển', N'Những tác phẩm có ảnh hưởng lâu dài trong lịch sử văn học.', N'/uploads/categories/van-hoc-kinh-dien.webp', 0, @Now, @Now);
ELSE
    UPDATE [Categories] SET [ImagePath] = COALESCE(NULLIF([ImagePath], N''), N'/uploads/categories/van-hoc-kinh-dien.webp'), [UpdatedAt] = @Now WHERE [Name] = N'Văn học kinh điển' AND [IsDeleted] = 0;

-- 4. Tác giả
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Alex Michaelides' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Alex Michaelides', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Arkady & Boris Strugatsky' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Arkady & Boris Strugatsky', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Arthur C. Clarke' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Arthur C. Clarke', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Bianca Sparacino' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Bianca Sparacino', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Brian Tracy' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Brian Tracy', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Brianna Wiest' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Brianna Wiest', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Charles Petzold' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Charles Petzold', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Colleen Hoover' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Colleen Hoover', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Dan Simmons' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Dan Simmons', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Holly Black' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Holly Black', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Iain M. Banks' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Iain M. Banks', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Isaac Asimov' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Isaac Asimov', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'James Clear' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'James Clear', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Jeff Kinney' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Jeff Kinney', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Jenny Han' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Jenny Han', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Jordan B. Peterson' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Jordan B. Peterson', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Joseph Murphy' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Joseph Murphy', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Joseph Nguyen' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Joseph Nguyen', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Kevin Beaver' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Kevin Beaver', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Lưu Từ Hân' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Lưu Từ Hân', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Mark Lutz' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Mark Lutz', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Mary Shelley' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Mary Shelley', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Neil A. Campbell' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Neil A. Campbell', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Oscar Wilde' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Oscar Wilde', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Steven Levy' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Steven Levy', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Susanna S. Epp' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Susanna S. Epp', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'Tahereh Mafi' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Tahereh Mafi', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Authors] WHERE [Name] = N'William Gibson' AND [IsDeleted] = 0)
    INSERT INTO [Authors] ([Name], [Nationality], [Biography], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'William Gibson', NULL, N'Tác giả của đầu sách trong bộ dữ liệu trình diễn LibraryHub. Metadata bìa tham chiếu Open Library.', 0, @Now, @Now);

-- 5. Nhà xuất bản
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Actes Sud' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Actes Sud', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Addison-Wesley' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Addison-Wesley', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Anchor Press/Doubleday' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Anchor Press/Doubleday', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Atria Books' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Atria Books', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Audio Literature' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Audio Literature', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Authors Equity' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Authors Equity', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Classic Comic Store' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Classic Comic Store', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Debolsillo' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Debolsillo', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Editorial Planeta' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Editorial Planeta', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Granada' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Granada', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'HarperCollins' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'HarperCollins', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Head of Zeus' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Head of Zeus', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Holly Black Editions' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Holly Black Editions', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Illustrated Editions Co.' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Illustrated Editions Co.', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Microsoft Press' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Microsoft Press', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'MLBD' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'MLBD', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Orbit' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Orbit', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'O''Reilly' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'O''Reilly', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Orion Publishing Group' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Orion Publishing Group', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Planeta' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Planeta', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Presvika' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Presvika', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Robert Laffont' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Robert Laffont', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Simon & Schuster BFYR' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Simon & Schuster BFYR', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Spectra/Bantam Books' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Spectra/Bantam Books', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Stalker Editions' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Stalker Editions', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Thought Catalog' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Thought Catalog', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Thought Catalog Books' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Thought Catalog Books', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Wadsworth Pub. Co.' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Wadsworth Pub. Co.', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Wildside Press' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Wildside Press', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Wiley Pub.' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Wiley Pub.', NULL, NULL, NULL, NULL, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Publishers] WHERE [Name] = N'Wilhelm Heyne Verlag' AND [IsDeleted] = 0)
    INSERT INTO [Publishers] ([Name], [Address], [Phone], [Email], [Website], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'Wilhelm Heyne Verlag', NULL, NULL, NULL, NULL, 0, @Now, @Now);

-- 6. Kệ sách
IF NOT EXISTS (SELECT 1 FROM [Shelves] WHERE [Code] = N'DEMO-SC01' AND [IsDeleted] = 0)
    INSERT INTO [Shelves] ([Code], [LocationCode], [Name], [Area], [Description], [Capacity], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-SC01', N'LH-DEMO-SC01', N'Khoa học tự nhiên', N'Tầng 2', N'Kệ dữ liệu mẫu: Khoa học tự nhiên', 300, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0)
    INSERT INTO [Shelves] ([Code], [LocationCode], [Name], [Area], [Description], [Capacity], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-SF01', N'LH-DEMO-SF01', N'Khoa học viễn tưởng', N'Tầng 1', N'Kệ dữ liệu mẫu: Khoa học viễn tưởng', 300, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Shelves] WHERE [Code] = N'DEMO-CS02' AND [IsDeleted] = 0)
    INSERT INTO [Shelves] ([Code], [LocationCode], [Name], [Area], [Description], [Capacity], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-CS02', N'LH-DEMO-CS02', N'Lập trình và bảo mật', N'Tầng 2', N'Kệ dữ liệu mẫu: Lập trình & bảo mật', 300, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Shelves] WHERE [Code] = N'DEMO-SH01' AND [IsDeleted] = 0)
    INSERT INTO [Shelves] ([Code], [LocationCode], [Name], [Area], [Description], [Capacity], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-SH01', N'LH-DEMO-SH01', N'Phát triển bản thân', N'Tầng 1', N'Kệ dữ liệu mẫu: Phát triển bản thân', 300, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Shelves] WHERE [Code] = N'DEMO-SH02' AND [IsDeleted] = 0)
    INSERT INTO [Shelves] ([Code], [LocationCode], [Name], [Area], [Description], [Capacity], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-SH02', N'LH-DEMO-SH02', N'Tâm lý và chữa lành', N'Tầng 1', N'Kệ dữ liệu mẫu: Tâm lý & chữa lành', 300, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Shelves] WHERE [Code] = N'DEMO-FI01' AND [IsDeleted] = 0)
    INSERT INTO [Shelves] ([Code], [LocationCode], [Name], [Area], [Description], [Capacity], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-FI01', N'LH-DEMO-FI01', N'Tiểu thuyết đương đại', N'Tầng 1', N'Kệ dữ liệu mẫu: Tiểu thuyết đương đại', 300, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Shelves] WHERE [Code] = N'DEMO-CS01' AND [IsDeleted] = 0)
    INSERT INTO [Shelves] ([Code], [LocationCode], [Name], [Area], [Description], [Capacity], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-CS01', N'LH-DEMO-CS01', N'Toán và khoa học máy tính', N'Tầng 2', N'Kệ dữ liệu mẫu: Toán & khoa học máy tính', 300, 0, @Now, @Now);
IF NOT EXISTS (SELECT 1 FROM [Shelves] WHERE [Code] = N'DEMO-FI02' AND [IsDeleted] = 0)
    INSERT INTO [Shelves] ([Code], [LocationCode], [Name], [Area], [Description], [Capacity], [IsDeleted], [CreatedAt], [UpdatedAt]) VALUES (N'DEMO-FI02', N'LH-DEMO-FI02', N'Văn học kinh điển', N'Tầng 1', N'Kệ dữ liệu mẫu: Văn học kinh điển', 300, 0, @Now, @Now);

-- 7. Đầu sách mẫu (32 sách kèm ảnh bìa WebP cục bộ)
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781250237170')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781250237170', N'The Silent Patient', N'Tiểu thuyết tâm lý bí ẩn xoay quanh một nữ họa sĩ im lặng sau biến cố.', N'Bản dữ liệu trình diễn', N'tâm lý, bí ẩn, điều tra', 2018, N'LibraryHub rich demo seed',
           352, N'Tiếng Anh', 169000.00, 12, 8, 16,
           N'/uploads/book-covers/seed-9781250237170.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tiểu thuyết đương đại' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Alex Michaelides' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Orion Publishing Group' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-FI01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780671458423')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780671458423', N'Roadside Picnic', N'Tiểu thuyết khoa học viễn tưởng về vùng cấm, di vật ngoài hành tinh và lòng tham.', N'Bản dữ liệu trình diễn', N'vùng cấm, ngoài hành tinh, triết học', 1978, N'LibraryHub rich demo seed',
           170, N'Tiếng Anh', 135000.00, 6, 3, 16,
           N'/uploads/book-covers/seed-9780671458423.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Arkady & Boris Strugatsky' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Stalker Editions' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781850180005')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781850180005', N'2001: A Space Odyssey', N'Hành trình khoa học viễn tưởng kinh điển về trí tuệ nhân tạo và khám phá không gian.', N'Bản dữ liệu trình diễn', N'không gian, trí tuệ nhân tạo, tương lai', 1968, N'LibraryHub rich demo seed',
           237, N'Tiếng Anh', 155000.00, 9, 6, 14,
           N'/uploads/book-covers/seed-9781850180005.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Arthur C. Clarke' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Debolsillo' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781949759297')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781949759297', N'A Gentle Reminder', N'Những lời nhắc dịu dàng về giá trị bản thân, ranh giới và sự trưởng thành.', N'Bản dữ liệu trình diễn', N'giá trị bản thân, chữa lành, cảm xúc', 2020, N'LibraryHub rich demo seed',
           146, N'Tiếng Anh', 119000.00, 9, 6, 14,
           N'/uploads/book-covers/seed-9781949759297.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tâm lý & chữa lành' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Bianca Sparacino' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Thought Catalog' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SH02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781605090962')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781605090962', N'Eat That Frog!', N'Phương pháp ưu tiên việc quan trọng và hạn chế trì hoãn trong công việc.', N'Bản dữ liệu trình diễn', N'năng suất, trì hoãn, quản lý thời gian', 2001, N'LibraryHub rich demo seed',
           128, N'Tiếng Anh', 99000.00, 14, 11, 14,
           N'/uploads/book-covers/seed-9781605090962.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Phát triển bản thân' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Brian Tracy' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Audio Literature' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SH01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781949759440')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781949759440', N'When You''re Ready, This Is How You Heal', N'Các bài viết ngắn về quá trình hồi phục và xây dựng lại kết nối với chính mình.', N'Bản dữ liệu trình diễn', N'hồi phục, chữa lành, tự nhận thức', 2022, N'LibraryHub rich demo seed',
           224, N'Tiếng Anh', 155000.00, 7, 4, 14,
           N'/uploads/book-covers/seed-9781949759440.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tâm lý & chữa lành' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Brianna Wiest' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Thought Catalog Books' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SH02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9786070788734')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9786070788734', N'The Mountain Is You', N'Hướng dẫn nhận diện hành vi tự cản trở và xây dựng khả năng thích nghi cảm xúc.', N'Bản dữ liệu trình diễn', N'chữa lành, cảm xúc, thay đổi', 2020, N'LibraryHub rich demo seed',
           248, N'Tiếng Anh', 149000.00, 11, 7, 14,
           N'/uploads/book-covers/seed-9786070788734.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tâm lý & chữa lành' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Brianna Wiest' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Thought Catalog Books' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SH02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780735605053')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780735605053', N'Code', N'Giải thích cách máy tính hoạt động từ mã Morse, mạch điện đến kiến trúc phần mềm.', N'Bản dữ liệu trình diễn', N'mã hóa, kiến trúc máy tính, nền tảng', 1999, N'LibraryHub rich demo seed',
           393, N'Tiếng Anh', 198000.00, 10, 7, 14,
           N'/uploads/book-covers/seed-9780735605053.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Lập trình & bảo mật' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Charles Petzold' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Microsoft Press' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-CS02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9788408258360')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9788408258360', N'It Ends With Us', N'Tiểu thuyết đương đại về tình yêu, lựa chọn khó khăn và sức mạnh để thay đổi.', N'Bản dữ liệu trình diễn', N'tình cảm, gia đình, lựa chọn', 2012, N'LibraryHub rich demo seed',
           384, N'Tiếng Anh', 179000.00, 11, 7, 16,
           N'/uploads/book-covers/seed-9788408258360.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tiểu thuyết đương đại' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Colleen Hoover' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Atria Books' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-FI01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781491514931')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781491514931', N'The Fall of Hyperion', N'Tiếp nối hành trình khoa học viễn tưởng về trí tuệ nhân tạo và số phận nhân loại.', N'Bản dữ liệu trình diễn', N'không gian, trí tuệ nhân tạo, sử thi', 1990, N'LibraryHub rich demo seed',
           561, N'Tiếng Anh', 185000.00, 7, 4, 16,
           N'/uploads/book-covers/seed-9781491514931.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Dan Simmons' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Robert Laffont' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781955876162')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781955876162', N'The Cruel Prince', N'Tiểu thuyết kỳ ảo về quyền lực, âm mưu và hành trình tìm vị trí trong thế giới tiên.', N'Bản dữ liệu trình diễn', N'kỳ ảo, quyền lực, tuổi trẻ', 2018, N'LibraryHub rich demo seed',
           370, N'Tiếng Anh', 165000.00, 10, 6, 13,
           N'/uploads/book-covers/seed-9781955876162.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tiểu thuyết đương đại' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Holly Black' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Holly Black Editions' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-FI01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780356521640')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780356521640', N'The Player of Games', N'Tiểu thuyết về trò chơi, quyền lực và một nền văn minh ngoài Trái Đất.', N'Bản dữ liệu trình diễn', N'không gian, trò chơi, xã hội', 1988, N'LibraryHub rich demo seed',
           320, N'Tiếng Anh', 145000.00, 8, 5, 16,
           N'/uploads/book-covers/seed-9780356521640.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Iain M. Banks' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Orbit' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9783453318670')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9783453318670', N'The Foundation Trilogy', N'Bộ sử thi khoa học viễn tưởng về khoa học dự báo và sự suy tàn của đế chế thiên hà.', N'Bản dữ liệu trình diễn', N'đế chế, thiên hà, khoa học dự báo', 1950, N'LibraryHub rich demo seed',
           605, N'Tiếng Anh', 229000.00, 8, 3, 14,
           N'/uploads/book-covers/seed-9783453318670.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Isaac Asimov' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Wilhelm Heyne Verlag' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9788427014060')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9788427014060', N'The Caves of Steel', N'Truyện trinh thám khoa học viễn tưởng về robot và xã hội đô thị tương lai.', N'Bản dữ liệu trình diễn', N'robot, trinh thám, tương lai', 1953, N'LibraryHub rich demo seed',
           259, N'Tiếng Anh', 139000.00, 9, 6, 14,
           N'/uploads/book-covers/seed-9788427014060.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Isaac Asimov' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Granada' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9789685960434')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9789685960434', N'The Naked Sun', N'Vụ án robot trong một xã hội xa lạ, nơi con người tránh tiếp xúc trực tiếp.', N'Bản dữ liệu trình diễn', N'robot, trinh thám, xã hội tương lai', 1954, N'LibraryHub rich demo seed',
           226, N'Tiếng Anh', 135000.00, 7, 4, 14,
           N'/uploads/book-covers/seed-9789685960434.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Isaac Asimov' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'MLBD' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9798545118748')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9798545118748', N'Atomic Habits', N'Cách xây dựng thói quen tốt bằng những thay đổi nhỏ, rõ ràng và có thể duy trì.', N'Bản dữ liệu trình diễn', N'thói quen, cải thiện, năng suất', 2016, N'LibraryHub rich demo seed',
           322, N'Tiếng Anh', 175000.00, 18, 12, 14,
           N'/uploads/book-covers/seed-9798545118748.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Phát triển bản thân' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'James Clear' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Editorial Planeta' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SH01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780143774266')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780143774266', N'Diary of a Wimpy Kid', N'Nhật ký hài hước về trường học, gia đình và những rắc rối thường ngày.', N'Bản dữ liệu trình diễn', N'hài hước, trường học, thiếu nhi', 2007, N'LibraryHub rich demo seed',
           224, N'Tiếng Anh', 119000.00, 15, 12, 9,
           N'/uploads/book-covers/seed-9780143774266.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tiểu thuyết đương đại' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Jeff Kinney' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Presvika' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-FI01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780241753859')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780241753859', N'The Summer I Turned Pretty Trilogy', N'Bộ truyện trưởng thành về mùa hè, gia đình, tình bạn và những lựa chọn đầu đời.', N'Bản dữ liệu trình diễn', N'tuổi trẻ, gia đình, tình bạn', 2009, N'LibraryHub rich demo seed',
           851, N'Tiếng Anh', 239000.00, 7, 5, 13,
           N'/uploads/book-covers/seed-9780241753859.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tiểu thuyết đương đại' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Jenny Han' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Simon & Schuster BFYR' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-FI01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780345816023')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780345816023', N'12 Rules for Life', N'Mười hai nguyên tắc suy ngẫm về trách nhiệm cá nhân, trật tự và ý nghĩa cuộc sống.', N'Bản dữ liệu trình diễn', N'nguyên tắc sống, trách nhiệm, tâm lý', 2015, N'LibraryHub rich demo seed',
           480, N'Tiếng Anh', 189000.00, 8, 2, 16,
           N'/uploads/book-covers/seed-9780345816023.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Phát triển bản thân' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Jordan B. Peterson' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Planeta' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SH01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9789937074391')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9789937074391', N'The Power of Your Subconscious Mind', N'Khám phá ảnh hưởng của tiềm thức lên thói quen, niềm tin và lựa chọn hằng ngày.', N'Bản dữ liệu trình diễn', N'tiềm thức, tư duy, thói quen', 1963, N'LibraryHub rich demo seed',
           222, N'Tiếng Anh', 125000.00, 10, 8, 14,
           N'/uploads/book-covers/seed-9789937074391.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Phát triển bản thân' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Joseph Murphy' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Wildside Press' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SH01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9798893310153')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9798893310153', N'Don''t Believe Everything You Think', N'Gợi ý cách quan sát suy nghĩ và giảm những vòng lặp tinh thần không cần thiết.', N'Bản dữ liệu trình diễn', N'suy nghĩ, nhận thức, bình an', 2022, N'LibraryHub rich demo seed',
           192, N'Tiếng Anh', 139000.00, 12, 9, 14,
           N'/uploads/book-covers/seed-9798893310153.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tâm lý & chữa lành' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Joseph Nguyen' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Authors Equity' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SH02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781119485544')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781119485544', N'Hacking for Dummies', N'Tổng quan thực hành về đánh giá lỗ hổng, kiểm thử và phòng vệ hệ thống.', N'Bản dữ liệu trình diễn', N'bảo mật, kiểm thử, an toàn thông tin', 2004, N'LibraryHub rich demo seed',
           396, N'Tiếng Anh', 225000.00, 5, 0, 18,
           N'/uploads/book-covers/seed-9781119485544.webp', 4, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Lập trình & bảo mật' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Kevin Beaver' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Wiley Pub.' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-CS02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781800249158')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781800249158', N'Death''s End', N'Phần kết của bộ Ba Vật Thể, mở rộng xung đột từ Trái Đất đến quy mô vũ trụ.', N'Bản dữ liệu trình diễn', N'vũ trụ, vật lý, văn minh ngoài Trái Đất', 2010, N'LibraryHub rich demo seed',
           724, N'Tiếng Anh', 219000.00, 8, 5, 16,
           N'/uploads/book-covers/seed-9781800249158.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Lưu Từ Hân' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Head of Zeus' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9788804686521')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9788804686521', N'The Dark Forest', N'Phần hai của bộ Ba Vật Thể với chiến lược sinh tồn giữa các nền văn minh.', N'Bản dữ liệu trình diễn', N'vũ trụ, chiến lược, văn minh', 2008, N'LibraryHub rich demo seed',
           574, N'Tiếng Anh', 205000.00, 9, 6, 16,
           N'/uploads/book-covers/seed-9788804686521.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Lưu Từ Hân' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Actes Sud' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780596158064')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780596158064', N'Learning Python', N'Tài liệu thực hành Python từ cú pháp nền tảng đến lập trình hướng đối tượng và module.', N'Bản dữ liệu trình diễn', N'Python, lập trình, phần mềm', 1999, N'LibraryHub rich demo seed',
           591, N'Tiếng Anh', 245000.00, 12, 8, 14,
           N'/uploads/book-covers/seed-9780596158064.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Lập trình & bảo mật' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Mark Lutz' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'O''Reilly' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-CS02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9798667360360')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9798667360360', N'Frankenstein', N'Tác phẩm kinh điển đặt câu hỏi về khoa học, trách nhiệm và bản chất con người.', N'Bản dữ liệu trình diễn', N'kinh điển, khoa học, trách nhiệm', 1818, N'LibraryHub rich demo seed',
           240, N'Tiếng Anh', 115000.00, 8, 0, 16,
           N'/uploads/book-covers/seed-9798667360360.webp', 4, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Văn học kinh điển' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Mary Shelley' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Classic Comic Store' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-FI02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780321623539')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780321623539', N'Biology', N'Giáo trình tổng quan về tế bào, di truyền, tiến hóa, sinh thái và đa dạng sinh học.', N'Bản dữ liệu trình diễn', N'sinh học, di truyền, tiến hóa', 1987, N'LibraryHub rich demo seed',
           1267, N'Tiếng Anh', 320000.00, 5, 2, 16,
           N'/uploads/book-covers/seed-9780321623539.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học tự nhiên' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Neil A. Campbell' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Addison-Wesley' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SC01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9786053243113')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9786053243113', N'The Picture of Dorian Gray', N'Tác phẩm kinh điển về cái đẹp, đạo đức và cái giá của ham muốn vĩnh cửu.', N'Bản dữ liệu trình diễn', N'kinh điển, đạo đức, nghệ thuật', 1890, N'LibraryHub rich demo seed',
           246, N'Tiếng Anh', 129000.00, 10, 7, 16,
           N'/uploads/book-covers/seed-9786053243113.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Văn học kinh điển' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Oscar Wilde' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Illustrated Editions Co.' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-FI02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9781449388393')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9781449388393', N'Hackers', N'Lịch sử văn hóa hacker và những con người tiên phong của ngành máy tính cá nhân.', N'Bản dữ liệu trình diễn', N'hacker, lịch sử máy tính, công nghệ', 1984, N'LibraryHub rich demo seed',
           456, N'Tiếng Anh', 210000.00, 6, 3, 16,
           N'/uploads/book-covers/seed-9781449388393.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Lập trình & bảo mật' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Steven Levy' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Anchor Press/Doubleday' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-CS02' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780534359454')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780534359454', N'Discrete Mathematics with Applications', N'Giáo trình nhập môn toán rời rạc với logic, tổ hợp, đồ thị và nhiều bài tập ứng dụng.', N'Bản dữ liệu trình diễn', N'toán rời rạc, logic, đồ thị', 1990, N'LibraryHub rich demo seed',
           889, N'Tiếng Anh', 285000.00, 8, 5, 16,
           N'/uploads/book-covers/seed-9780534359454.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Toán & khoa học máy tính' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Susanna S. Epp' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Wadsworth Pub. Co.' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-CS01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9780062111234')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9780062111234', N'Shatter Me', N'Câu chuyện giả tưởng tuổi trẻ về quyền năng, tự do và khả năng lựa chọn.', N'Bản dữ liệu trình diễn', N'giả tưởng, tuổi trẻ, tự do', 2011, N'LibraryHub rich demo seed',
           357, N'Tiếng Anh', 159000.00, 9, 5, 13,
           N'/uploads/book-covers/seed-9780062111234.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Tiểu thuyết đương đại' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'Tahereh Mafi' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'HarperCollins' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-FI01' AND [IsDeleted] = 0 ORDER BY [Id]) s;
IF NOT EXISTS (SELECT 1 FROM [Books] WHERE [Isbn] = N'9788576571100')
    INSERT INTO [Books]
        ([Isbn], [Title], [Description], [Edition], [Keywords], [PublicationYear], [CreatedBy],
         [PageCount], [Language], [Price], [TotalQuantity], [AvailableQuantity], [MinimumAge],
         [CoverImagePath], [Status], [ViewCount], [CategoryId], [AuthorId], [PublisherId], [ShelfId],
         [IsDeleted], [CreatedAt], [UpdatedAt])
    SELECT N'9788576571100', N'The Difference Engine', N'Tiểu thuyết giả tưởng về một thế giới nơi máy tính cơ khí làm thay đổi lịch sử.', N'Bản dữ liệu trình diễn', N'công nghệ, lịch sử giả tưởng, steampunk', 1990, N'LibraryHub rich demo seed',
           395, N'Tiếng Anh', 168000.00, 7, 4, 16,
           N'/uploads/book-covers/seed-9788576571100.webp', 0, 0, c.[Id], a.[Id], p.[Id], s.[Id],
           0, @Now, @Now
    FROM (SELECT TOP (1) [Id] FROM [Categories] WHERE [Name] = N'Khoa học viễn tưởng' AND [IsDeleted] = 0 ORDER BY [Id]) c
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Authors] WHERE [Name] = N'William Gibson' AND [IsDeleted] = 0 ORDER BY [Id]) a
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Publishers] WHERE [Name] = N'Spectra/Bantam Books' AND [IsDeleted] = 0 ORDER BY [Id]) p
    CROSS JOIN (SELECT TOP (1) [Id] FROM [Shelves] WHERE [Code] = N'DEMO-SF01' AND [IsDeleted] = 0 ORDER BY [Id]) s;

COMMIT TRANSACTION;
GO

SELECT
    (SELECT COUNT(*) FROM [Categories] WHERE [IsDeleted] = 0) AS [CategoriesCount],
    (SELECT COUNT(*) FROM [Books] WHERE [IsDeleted] = 0) AS [BooksCount],
    (SELECT COUNT(*) FROM INFORMATION_SCHEMA.TABLES WHERE TABLE_TYPE = 'BASE TABLE') AS [TotalTables];
GO
