USE ZhukovskyAppealsDb;
GO

IF COL_LENGTH('dbo.Citizens', 'LastName') IS NULL ALTER TABLE dbo.Citizens ADD LastName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Citizens', 'FirstName') IS NULL ALTER TABLE dbo.Citizens ADD FirstName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Citizens', 'MiddleName') IS NULL ALTER TABLE dbo.Citizens ADD MiddleName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Citizens', 'Email') IS NULL ALTER TABLE dbo.Citizens ADD Email NVARCHAR(150) NULL;
IF COL_LENGTH('dbo.Citizens', 'BirthDate') IS NULL ALTER TABLE dbo.Citizens ADD BirthDate DATE NULL;
IF COL_LENGTH('dbo.Citizens', 'PassportNumber') IS NULL ALTER TABLE dbo.Citizens ADD PassportNumber NVARCHAR(20) NULL;
GO

IF COL_LENGTH('dbo.Employees', 'LastName') IS NULL ALTER TABLE dbo.Employees ADD LastName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Employees', 'FirstName') IS NULL ALTER TABLE dbo.Employees ADD FirstName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Employees', 'MiddleName') IS NULL ALTER TABLE dbo.Employees ADD MiddleName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Employees', 'WorkPhone') IS NULL ALTER TABLE dbo.Employees ADD WorkPhone NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Employees', 'Email') IS NULL ALTER TABLE dbo.Employees ADD Email NVARCHAR(150) NULL;
GO

IF COL_LENGTH('dbo.Appeals', 'RegistrationNumber') IS NULL ALTER TABLE dbo.Appeals ADD RegistrationNumber NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Appeals', 'Channel') IS NULL ALTER TABLE dbo.Appeals ADD Channel NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Appeals', 'PriorityCode') IS NULL ALTER TABLE dbo.Appeals ADD PriorityCode NVARCHAR(20) NULL;
GO

IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE name = 'IX_Citizens_LastFirst' AND object_id = OBJECT_ID('dbo.Citizens'))
BEGIN
    CREATE INDEX IX_Citizens_LastFirst ON dbo.Citizens(LastName, FirstName);
END
GO

UPDATE dbo.Citizens
SET LastName = ISNULL(LastName, FullName),
    FirstName = ISNULL(FirstName, N''),
    MiddleName = ISNULL(MiddleName, N'')
WHERE LastName IS NULL;
GO

UPDATE dbo.Employees
SET LastName = ISNULL(LastName, FullName),
    FirstName = ISNULL(FirstName, N''),
    MiddleName = ISNULL(MiddleName, N'')
WHERE LastName IS NULL;
GO
