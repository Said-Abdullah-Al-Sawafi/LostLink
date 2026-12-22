IF DB_ID(N'LostLinkPhase2') IS NULL CREATE DATABASE LostLinkPhase2;
GO
USE LostLinkPhase2;
GO
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF OBJECT_ID(N'dbo.Users',N'U') IS NULL
BEGIN
    CREATE TABLE dbo.Users (
        Id int IDENTITY PRIMARY KEY,
        Username nvarchar(40) NOT NULL UNIQUE,
        PasswordHash nvarchar(512) NOT NULL,
        Email nvarchar(100) NOT NULL UNIQUE,
        Phone nvarchar(25) NOT NULL,
        IsAdmin bit NOT NULL DEFAULT 0
    );
    CREATE TABLE dbo.LostItems (
        Id int IDENTITY PRIMARY KEY,
        UserId int NOT NULL REFERENCES dbo.Users(Id),
        OwnerName nvarchar(60) NOT NULL,
        ContactEmail nvarchar(100) NOT NULL,
        Category int NOT NULL CHECK (Category BETWEEN 0 AND 8),
        Colour nvarchar(30) NOT NULL,
        Brand nvarchar(30) NULL,
        Location nvarchar(60) NOT NULL,
        DateLost date NOT NULL CHECK (DateLost <= CONVERT(date, SYSDATETIME())),
        Description nvarchar(400) NOT NULL CHECK (LEN(Description) >= 10),
        EstimatedValueOmr int NULL CHECK (EstimatedValueOmr BETWEEN 0 AND 5000),
        Status int NOT NULL DEFAULT 0 CHECK (Status BETWEEN 0 AND 3),
        ReportedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
    CREATE TABLE dbo.FoundItems (
        Id int IDENTITY PRIMARY KEY,
        UserId int NOT NULL REFERENCES dbo.Users(Id),
        FinderName nvarchar(60) NOT NULL,
        ContactEmail nvarchar(100) NOT NULL,
        Category int NOT NULL CHECK (Category BETWEEN 0 AND 8),
        Colour nvarchar(30) NOT NULL,
        Brand nvarchar(30) NULL,
        Location nvarchar(60) NOT NULL,
        DateFound date NOT NULL CHECK (DateFound <= CONVERT(date, SYSDATETIME())),
        Description nvarchar(400) NOT NULL CHECK (LEN(Description) >= 10),
        SecretQuestion nvarchar(200) NOT NULL CHECK (LEN(SecretQuestion) >= 8),
        SecretAnswer nvarchar(200) NOT NULL CHECK (LEN(SecretAnswer) >= 2),
        PickupPoint nvarchar(100) NOT NULL DEFAULT N'',
        Status int NOT NULL DEFAULT 0 CHECK (Status BETWEEN 0 AND 3),
        ReportedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
    CREATE TABLE dbo.Claims (
        Id int IDENTITY PRIMARY KEY,
        UserId int NOT NULL REFERENCES dbo.Users(Id),
        FoundItemId int NOT NULL REFERENCES dbo.FoundItems(Id),
        LostItemId int NULL REFERENCES dbo.LostItems(Id),
        ClaimantName nvarchar(60) NOT NULL,
        ClaimantEmail nvarchar(100) NOT NULL,
        AnswerGiven nvarchar(200) NOT NULL CHECK (LEN(AnswerGiven) >= 2),
        Status int NOT NULL DEFAULT 0 CHECK (Status BETWEEN 0 AND 2),
        SubmittedAt datetime2 NOT NULL DEFAULT SYSUTCDATETIME()
    );
    CREATE UNIQUE INDEX UX_Claims_ApprovedFound ON dbo.Claims(FoundItemId) WHERE Status = 1;
    CREATE UNIQUE INDEX UX_Claims_PendingUser ON dbo.Claims(FoundItemId, UserId) WHERE Status = 0;
    INSERT dbo.Users (Username, PasswordHash, Email, Phone, IsAdmin)
    VALUES (N'campus-admin', N'', N'desk@lostlink.example', N'+96824000001', 1),
           (N'campus-student', N'', N'student@lostlink.example', N'+96824000002', 0);
    DECLARE @student int = (SELECT Id FROM dbo.Users WHERE Username = N'campus-student');
    DECLARE @desk int = (SELECT Id FROM dbo.Users WHERE Username = N'campus-admin');
    INSERT dbo.LostItems (UserId, OwnerName, ContactEmail, Category, Colour, Brand, Location, DateLost, Description, EstimatedValueOmr)
    VALUES (@student,N'Salim Al-Balushi',N'student@lostlink.example',0,N'Blue',N'Apple',N'Main Library','20261020',
            N'iPhone in a blue case with a cat sticker on the back, near the study desks',350),
           (@student,N'Salim Al-Balushi',N'student@lostlink.example',1,N'Silver',NULL,N'Science Block car park','20261018',
            N'Keys with a red Omani flag keyring and a small torch',NULL);
    DECLARE @phoneLost int = (SELECT Id FROM dbo.LostItems WHERE Category = 0);
    INSERT dbo.FoundItems (UserId, FinderName, ContactEmail, Category, Colour, Brand, Location, DateFound, Description, SecretQuestion, SecretAnswer, PickupPoint)
    VALUES (@desk,N'Library Security Desk',N'desk@lostlink.example',0,N'Blue',N'Apple',N'Main Library','20261021',
            N'Smartphone with a cat sticker on the back, handed in at the front desk',N'What is the lock-screen wallpaper?',N'cat',N'Security Office, Building 12'),
           (@desk,N'Student Affairs Desk',N'desk@lostlink.example',2,N'Brown',N'Nike',N'Cafeteria','20261022',
            N'Small brown wallet with a student ID card inside',N'Which bank card is in the leftmost slot?',N'Bank Muscat',N'Student Centre');
    INSERT dbo.Claims (UserId,FoundItemId,LostItemId,ClaimantName,ClaimantEmail,AnswerGiven)
    SELECT @student,Id,@phoneLost,N'Salim Al-Balushi',N'student@lostlink.example',N'cat' FROM dbo.FoundItems WHERE Category = 0;
END;
COMMIT;
GO
-- Phase 3 sample data: a second member and more reports. Added once, also to an existing Phase 2 database.
SET XACT_ABORT ON;
BEGIN TRANSACTION;
IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'campus-finder')
   AND EXISTS (SELECT 1 FROM dbo.Users WHERE Username = N'campus-student')
BEGIN
    INSERT dbo.Users (Username, PasswordHash, Email, Phone)
    VALUES (N'campus-finder', N'', N'finder@lostlink.example', N'+96824000003');
    DECLARE @finder int = SCOPE_IDENTITY();
    DECLARE @member int = (SELECT Id FROM dbo.Users WHERE Username = N'campus-student');
    INSERT dbo.LostItems (UserId, OwnerName, ContactEmail, Category, Colour, Brand, Location, DateLost, Description, EstimatedValueOmr)
    VALUES (@member,N'Salim Al-Balushi',N'student@lostlink.example',3,N'Black',N'Adidas',N'Sports Complex','20261130',
            N'Backpack with a laptop sleeve and a blue water bottle in the side pocket',25),
           (@finder,N'Maryam Al-Harthi',N'finder@lostlink.example',6,N'Silver',N'Casio',N'Engineering Block','20261207',
            N'Wrist watch with a metal strap, scratched near the clasp',30);
    INSERT dbo.FoundItems (UserId, FinderName, ContactEmail, Category, Colour, Brand, Location, DateFound, Description, SecretQuestion, SecretAnswer, PickupPoint)
    VALUES (@finder,N'Maryam Al-Harthi',N'finder@lostlink.example',3,N'Black',N'Adidas',N'Sports Complex','20261201',
            N'Backpack left on the bleachers, has a laptop sleeve inside',N'What is in the side pocket?',N'blue water bottle',N'Sports Complex reception'),
           (@finder,N'Maryam Al-Harthi',N'finder@lostlink.example',5,N'Green',NULL,N'Main Library','20261210',
            N'Folder with printed lecture notes and a timetable',N'Which course is written on the cover?',N'Statistics',N'Main Library front desk');
END;
COMMIT;
GO
CREATE OR ALTER VIEW dbo.ReportDirectory
AS
    SELECT Id, CAST(1 AS bit) AS IsLost, Category, Colour, Brand, Location, DateLost AS ItemDate, Status
    FROM dbo.LostItems
    UNION ALL
    SELECT Id, CAST(0 AS bit), Category, Colour, Brand, Location, DateFound, Status
    FROM dbo.FoundItems;
GO
