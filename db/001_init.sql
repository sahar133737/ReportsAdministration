SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO

IF DB_ID(N'ZhukovskyAppealsDb') IS NULL
BEGIN
    CREATE DATABASE ZhukovskyAppealsDb;
END
GO

USE ZhukovskyAppealsDb;
GO

IF OBJECT_ID('dbo.AuditLog', 'U') IS NOT NULL DROP TABLE dbo.AuditLog;
IF OBJECT_ID('dbo.Attachments', 'U') IS NOT NULL DROP TABLE dbo.Attachments;
IF OBJECT_ID('dbo.OutgoingResponses', 'U') IS NOT NULL DROP TABLE dbo.OutgoingResponses;
IF OBJECT_ID('dbo.AppealStatusHistory', 'U') IS NOT NULL DROP TABLE dbo.AppealStatusHistory;
IF OBJECT_ID('dbo.AppealAssignments', 'U') IS NOT NULL DROP TABLE dbo.AppealAssignments;
IF OBJECT_ID('dbo.Appeals', 'U') IS NOT NULL DROP TABLE dbo.Appeals;
IF OBJECT_ID('dbo.AppealStatuses', 'U') IS NOT NULL DROP TABLE dbo.AppealStatuses;
IF OBJECT_ID('dbo.AppealTopics', 'U') IS NOT NULL DROP TABLE dbo.AppealTopics;
IF OBJECT_ID('dbo.Citizens', 'U') IS NOT NULL DROP TABLE dbo.Citizens;
IF OBJECT_ID('dbo.Employees', 'U') IS NOT NULL DROP TABLE dbo.Employees;
IF OBJECT_ID('dbo.Positions', 'U') IS NOT NULL DROP TABLE dbo.Positions;
IF OBJECT_ID('dbo.Departments', 'U') IS NOT NULL DROP TABLE dbo.Departments;
IF OBJECT_ID('dbo.UserRoles', 'U') IS NOT NULL DROP TABLE dbo.UserRoles;
IF OBJECT_ID('dbo.Users', 'U') IS NOT NULL DROP TABLE dbo.Users;
IF OBJECT_ID('dbo.Roles', 'U') IS NOT NULL DROP TABLE dbo.Roles;
GO

CREATE TABLE dbo.Roles (
    RoleId INT IDENTITY(1,1) PRIMARY KEY,
    Code NVARCHAR(50) NOT NULL UNIQUE,
    Name NVARCHAR(100) NOT NULL
);

CREATE TABLE dbo.Users (
    UserId INT IDENTITY(1,1) PRIMARY KEY,
    Login NVARCHAR(100) NOT NULL UNIQUE,
    PasswordHash VARBINARY(256) NOT NULL,
    PasswordSalt VARBINARY(128) NOT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (1),
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME())
);

CREATE TABLE dbo.UserRoles (
    UserId INT NOT NULL,
    RoleId INT NOT NULL,
    PRIMARY KEY(UserId, RoleId),
    CONSTRAINT FK_UserRoles_Users FOREIGN KEY(UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_UserRoles_Roles FOREIGN KEY(RoleId) REFERENCES dbo.Roles(RoleId)
);

CREATE TABLE dbo.Departments (
    DepartmentId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL UNIQUE
);

CREATE TABLE dbo.Positions (
    PositionId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL UNIQUE
);

CREATE TABLE dbo.Employees (
    EmployeeId INT IDENTITY(1,1) PRIMARY KEY,
    LastName NVARCHAR(100) NULL,
    FirstName NVARCHAR(100) NULL,
    MiddleName NVARCHAR(100) NULL,
    FullName NVARCHAR(200) NOT NULL,
    DepartmentId INT NOT NULL,
    PositionId INT NOT NULL,
    WorkPhone NVARCHAR(50) NULL,
    Email NVARCHAR(150) NULL,
    UserId INT NULL,
    IsActive BIT NOT NULL CONSTRAINT DF_Employees_IsActive DEFAULT (1),
    CONSTRAINT FK_Employees_Departments FOREIGN KEY(DepartmentId) REFERENCES dbo.Departments(DepartmentId),
    CONSTRAINT FK_Employees_Positions FOREIGN KEY(PositionId) REFERENCES dbo.Positions(PositionId),
    CONSTRAINT FK_Employees_Users FOREIGN KEY(UserId) REFERENCES dbo.Users(UserId)
);

CREATE TABLE dbo.Citizens (
    CitizenId INT IDENTITY(1,1) PRIMARY KEY,
    LastName NVARCHAR(100) NULL,
    FirstName NVARCHAR(100) NULL,
    MiddleName NVARCHAR(100) NULL,
    FullName NVARCHAR(200) NOT NULL,
    Address NVARCHAR(400) NOT NULL,
    Phone NVARCHAR(50) NOT NULL,
    Email NVARCHAR(150) NULL,
    BirthDate DATE NULL,
    PassportNumber NVARCHAR(20) NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Citizens_CreatedAt DEFAULT (SYSUTCDATETIME())
);

CREATE TABLE dbo.AppealTopics (
    TopicId INT IDENTITY(1,1) PRIMARY KEY,
    Name NVARCHAR(200) NOT NULL UNIQUE,
    DefaultDueDays INT NOT NULL CONSTRAINT DF_AppealTopics_DefaultDueDays DEFAULT (30)
);

CREATE TABLE dbo.AppealStatuses (
    StatusId INT IDENTITY(1,1) PRIMARY KEY,
    Code NVARCHAR(50) NOT NULL UNIQUE,
    Name NVARCHAR(100) NOT NULL
);

CREATE TABLE dbo.Appeals (
    AppealId INT IDENTITY(1,1) PRIMARY KEY,
    CitizenId INT NOT NULL,
    TopicId INT NOT NULL,
    Description NVARCHAR(MAX) NOT NULL,
    ReceivedDate DATE NOT NULL,
    DueDate DATE NOT NULL,
    StatusId INT NOT NULL,
    CreatedByUserId INT NOT NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_Appeals_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt DATETIME2 NULL,
    CONSTRAINT FK_Appeals_Citizens FOREIGN KEY(CitizenId) REFERENCES dbo.Citizens(CitizenId),
    CONSTRAINT FK_Appeals_Topics FOREIGN KEY(TopicId) REFERENCES dbo.AppealTopics(TopicId),
    CONSTRAINT FK_Appeals_Status FOREIGN KEY(StatusId) REFERENCES dbo.AppealStatuses(StatusId),
    CONSTRAINT FK_Appeals_Users FOREIGN KEY(CreatedByUserId) REFERENCES dbo.Users(UserId)
);

CREATE TABLE dbo.AppealAssignments (
    AssignmentId INT IDENTITY(1,1) PRIMARY KEY,
    AppealId INT NOT NULL,
    EmployeeId INT NOT NULL,
    AssignedByUserId INT NOT NULL,
    AssignedAt DATETIME2 NOT NULL CONSTRAINT DF_AppealAssignments_AssignedAt DEFAULT (SYSUTCDATETIME()),
    IsCurrent BIT NOT NULL CONSTRAINT DF_AppealAssignments_IsCurrent DEFAULT (1),
    CONSTRAINT FK_AppealAssignments_Appeals FOREIGN KEY(AppealId) REFERENCES dbo.Appeals(AppealId),
    CONSTRAINT FK_AppealAssignments_Employees FOREIGN KEY(EmployeeId) REFERENCES dbo.Employees(EmployeeId),
    CONSTRAINT FK_AppealAssignments_Users FOREIGN KEY(AssignedByUserId) REFERENCES dbo.Users(UserId)
);

CREATE TABLE dbo.AppealStatusHistory (
    HistoryId INT IDENTITY(1,1) PRIMARY KEY,
    AppealId INT NOT NULL,
    StatusId INT NOT NULL,
    ChangedByUserId INT NOT NULL,
    ChangedAt DATETIME2 NOT NULL CONSTRAINT DF_AppealStatusHistory_ChangedAt DEFAULT (SYSUTCDATETIME()),
    Comment NVARCHAR(1000) NULL,
    CONSTRAINT FK_AppealStatusHistory_Appeals FOREIGN KEY(AppealId) REFERENCES dbo.Appeals(AppealId),
    CONSTRAINT FK_AppealStatusHistory_Status FOREIGN KEY(StatusId) REFERENCES dbo.AppealStatuses(StatusId),
    CONSTRAINT FK_AppealStatusHistory_Users FOREIGN KEY(ChangedByUserId) REFERENCES dbo.Users(UserId)
);

CREATE TABLE dbo.OutgoingResponses (
    ResponseId INT IDENTITY(1,1) PRIMARY KEY,
    AppealId INT NOT NULL UNIQUE,
    ResponseNumber NVARCHAR(100) NOT NULL,
    ResponseDate DATE NOT NULL,
    ResponseText NVARCHAR(MAX) NOT NULL,
    SignedByEmployeeId INT NOT NULL,
    CONSTRAINT FK_OutgoingResponses_Appeals FOREIGN KEY(AppealId) REFERENCES dbo.Appeals(AppealId),
    CONSTRAINT FK_OutgoingResponses_Employees FOREIGN KEY(SignedByEmployeeId) REFERENCES dbo.Employees(EmployeeId)
);

CREATE TABLE dbo.Attachments (
    AttachmentId INT IDENTITY(1,1) PRIMARY KEY,
    AppealId INT NOT NULL,
    FileName NVARCHAR(255) NOT NULL,
    FilePath NVARCHAR(400) NOT NULL,
    UploadedAt DATETIME2 NOT NULL CONSTRAINT DF_Attachments_UploadedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Attachments_Appeals FOREIGN KEY(AppealId) REFERENCES dbo.Appeals(AppealId)
);

CREATE TABLE dbo.AuditLog (
    AuditId BIGINT IDENTITY(1,1) PRIMARY KEY,
    UserId INT NULL,
    ActionType NVARCHAR(100) NOT NULL,
    EntityName NVARCHAR(100) NOT NULL,
    EntityId NVARCHAR(100) NULL,
    Details NVARCHAR(MAX) NULL,
    CreatedAt DATETIME2 NOT NULL CONSTRAINT DF_AuditLog_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_AuditLog_Users FOREIGN KEY(UserId) REFERENCES dbo.Users(UserId)
);
GO

CREATE INDEX IX_Citizens_FullName ON dbo.Citizens(FullName);
CREATE INDEX IX_Citizens_Phone ON dbo.Citizens(Phone);
CREATE INDEX IX_Appeals_ReceivedDueStatus ON dbo.Appeals(ReceivedDate, DueDate, StatusId);
CREATE INDEX IX_Appeals_TopicId ON dbo.Appeals(TopicId);
CREATE INDEX IX_AppealAssignments_EmployeeAssignedAt ON dbo.AppealAssignments(EmployeeId, AssignedAt);
CREATE INDEX IX_AppealStatusHistory_AppealChangedAt ON dbo.AppealStatusHistory(AppealId, ChangedAt DESC);
CREATE INDEX IX_AuditLog_EntityDate ON dbo.AuditLog(EntityName, CreatedAt DESC);
GO

IF OBJECT_ID('dbo.sp_RegisterAppeal', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_RegisterAppeal;
GO
CREATE PROCEDURE dbo.sp_RegisterAppeal
    @CitizenId INT,
    @TopicId INT,
    @Description NVARCHAR(MAX),
    @ReceivedDate DATE,
    @AssignedEmployeeId INT,
    @CreatedByUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @DueDate DATE;
        DECLARE @StatusId INT;
        DECLARE @AppealId INT;

        SELECT @DueDate = DATEADD(DAY, t.DefaultDueDays, @ReceivedDate)
        FROM dbo.AppealTopics t
        WHERE t.TopicId = @TopicId;

        SELECT @StatusId = s.StatusId FROM dbo.AppealStatuses s WHERE s.Code = N'NEW';

        INSERT INTO dbo.Appeals(CitizenId, TopicId, Description, ReceivedDate, DueDate, StatusId, CreatedByUserId)
        VALUES(@CitizenId, @TopicId, @Description, @ReceivedDate, @DueDate, @StatusId, @CreatedByUserId);

        SET @AppealId = SCOPE_IDENTITY();

        INSERT INTO dbo.AppealAssignments(AppealId, EmployeeId, AssignedByUserId)
        VALUES(@AppealId, @AssignedEmployeeId, @CreatedByUserId);

        INSERT INTO dbo.AppealStatusHistory(AppealId, StatusId, ChangedByUserId, Comment)
        VALUES(@AppealId, @StatusId, @CreatedByUserId, N'Обращение зарегистрировано');

        INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
        VALUES(@CreatedByUserId, N'CREATE', N'Appeal', CAST(@AppealId AS NVARCHAR(100)), N'Регистрация нового обращения');

        COMMIT TRANSACTION;
        SELECT @AppealId AS AppealId;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

IF OBJECT_ID('dbo.sp_CloseAppeal', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_CloseAppeal;
GO
CREATE PROCEDURE dbo.sp_CloseAppeal
    @AppealId INT,
    @ResponseNumber NVARCHAR(100),
    @ResponseDate DATE,
    @ResponseText NVARCHAR(MAX),
    @SignedByEmployeeId INT,
    @ChangedByUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        DECLARE @ClosedStatusId INT;
        SELECT @ClosedStatusId = StatusId FROM dbo.AppealStatuses WHERE Code = N'CLOSED';

        UPDATE dbo.Appeals
        SET StatusId = @ClosedStatusId, UpdatedAt = SYSUTCDATETIME()
        WHERE AppealId = @AppealId;

        INSERT INTO dbo.OutgoingResponses(AppealId, ResponseNumber, ResponseDate, ResponseText, SignedByEmployeeId)
        VALUES(@AppealId, @ResponseNumber, @ResponseDate, @ResponseText, @SignedByEmployeeId);

        INSERT INTO dbo.AppealStatusHistory(AppealId, StatusId, ChangedByUserId, Comment)
        VALUES(@AppealId, @ClosedStatusId, @ChangedByUserId, N'Обращение закрыто');

        INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
        VALUES(@ChangedByUserId, N'CLOSE', N'Appeal', CAST(@AppealId AS NVARCHAR(100)), N'Закрытие обращения и регистрация ответа');

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

IF OBJECT_ID('dbo.sp_ReassignDepartmentAppeals', 'P') IS NOT NULL DROP PROCEDURE dbo.sp_ReassignDepartmentAppeals;
GO
CREATE PROCEDURE dbo.sp_ReassignDepartmentAppeals
    @FromDepartmentId INT,
    @ToEmployeeId INT,
    @ChangedByUserId INT
AS
BEGIN
    SET NOCOUNT ON;
    BEGIN TRY
        BEGIN TRANSACTION;

        UPDATE aa
        SET IsCurrent = 0
        FROM dbo.AppealAssignments aa
        INNER JOIN dbo.Employees e ON e.EmployeeId = aa.EmployeeId
        WHERE aa.IsCurrent = 1 AND e.DepartmentId = @FromDepartmentId;

        INSERT INTO dbo.AppealAssignments(AppealId, EmployeeId, AssignedByUserId, IsCurrent)
        SELECT aa.AppealId, @ToEmployeeId, @ChangedByUserId, 1
        FROM dbo.AppealAssignments aa
        INNER JOIN dbo.Employees e ON e.EmployeeId = aa.EmployeeId
        WHERE aa.IsCurrent = 0
          AND e.DepartmentId = @FromDepartmentId
          AND aa.AssignedAt = (
              SELECT MAX(aa2.AssignedAt)
              FROM dbo.AppealAssignments aa2
              WHERE aa2.AppealId = aa.AppealId
          );

        INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
        VALUES(@ChangedByUserId, N'REASSIGN', N'AppealAssignments', NULL, N'Массовое переназначение обращений по отделу');

        COMMIT TRANSACTION;
    END TRY
    BEGIN CATCH
        IF @@TRANCOUNT > 0 ROLLBACK TRANSACTION;
        THROW;
    END CATCH
END
GO

INSERT INTO dbo.Roles(Code, Name) VALUES (N'ADMIN', N'Администратор'), (N'STAFF', N'Сотрудник');
INSERT INTO dbo.AppealStatuses(Code, Name) VALUES (N'NEW', N'Новый'), (N'IN_PROGRESS', N'В работе'), (N'CLOSED', N'Закрыт');
INSERT INTO dbo.AppealTopics(Name, DefaultDueDays) VALUES
    (N'ЖКХ', 30),
    (N'Благоустройство', 30),
    (N'Социальная поддержка', 30),
    (N'Земельные вопросы', 30);
GO
