USE ZhukovskyAppealsDb;
GO

SET NOCOUNT ON;

DECLARE @i INT = 1;
WHILE @i <= 25
BEGIN
    INSERT INTO dbo.Citizens(LastName, FirstName, MiddleName, FullName, Address, Phone, Email, BirthDate, PassportNumber)
    VALUES(
        CONCAT(N'Иванов', @i),
        CONCAT(N'Тест', @i),
        N'Петрович',
        CONCAT(N'Иванов', @i, N' Тест', @i, N' Петрович'),
        CONCAT(N'г. Жуковка, ул. Тестовая, д. ', @i),
        CONCAT(N'+7 (900) 100-', RIGHT('00' + CAST(@i AS NVARCHAR(2)), 2), N'-', RIGHT('00' + CAST((@i + 10) % 100 AS NVARCHAR(2)), 2)),
        CONCAT(N'test', @i, N'@mail.ru'),
        DATEADD(DAY, -@i * 300, CAST(GETDATE() AS DATE)),
        CONCAT(RIGHT('0000' + CAST(1000 + @i AS NVARCHAR(4)), 4), N' ', RIGHT('000000' + CAST(200000 + @i AS NVARCHAR(6)), 6))
    );
    SET @i += 1;
END
GO

DECLARE @deptId INT = (SELECT TOP(1) DepartmentId FROM dbo.Departments ORDER BY DepartmentId);
DECLARE @posId INT = (SELECT TOP(1) PositionId FROM dbo.Positions ORDER BY PositionId);

DECLARE @i INT = 1;
WHILE @i <= 20
BEGIN
    INSERT INTO dbo.Employees(LastName, FirstName, MiddleName, FullName, DepartmentId, PositionId, WorkPhone, Email, IsActive)
    VALUES(
        CONCAT(N'Сотрудник', @i),
        CONCAT(N'Имя', @i),
        N'Служебный',
        CONCAT(N'Сотрудник', @i, N' Имя', @i, N' Служебный'),
        @deptId,
        @posId,
        CONCAT(N'+7 (900) 200-', RIGHT('00' + CAST(@i AS NVARCHAR(2)), 2), N'-', RIGHT('00' + CAST((@i + 20) % 100 AS NVARCHAR(2)), 2)),
        CONCAT(N'worker', @i, N'@admin.local'),
        1
    );
    SET @i += 1;
END
GO

DECLARE @statusNew INT = (SELECT StatusId FROM dbo.AppealStatuses WHERE Code = N'NEW');
DECLARE @statusInProgress INT = (SELECT StatusId FROM dbo.AppealStatuses WHERE Code = N'IN_PROGRESS');
DECLARE @statusClosed INT = (SELECT StatusId FROM dbo.AppealStatuses WHERE Code = N'CLOSED');
DECLARE @adminUserId INT = (SELECT TOP(1) UserId FROM dbo.Users ORDER BY UserId);

DECLARE @i INT = 1;
WHILE @i <= 30
BEGIN
    DECLARE @citizenId INT = (SELECT TOP(1) CitizenId FROM dbo.Citizens ORDER BY NEWID());
    DECLARE @topicId INT = (SELECT TOP(1) TopicId FROM dbo.AppealTopics ORDER BY NEWID());
    DECLARE @employeeId INT = (SELECT TOP(1) EmployeeId FROM dbo.Employees WHERE IsActive = 1 ORDER BY NEWID());
    DECLARE @received DATE = DATEADD(DAY, -@i * 3, CAST(GETDATE() AS DATE));
    DECLARE @due DATE = DATEADD(DAY, 30, @received);
    DECLARE @statusId INT =
        CASE WHEN @i % 3 = 0 THEN @statusClosed
             WHEN @i % 2 = 0 THEN @statusInProgress
             ELSE @statusNew END;

    INSERT INTO dbo.Appeals(CitizenId, TopicId, Description, ReceivedDate, DueDate, StatusId, CreatedByUserId)
    VALUES(@citizenId, @topicId, CONCAT(N'Тестовое обращение №', @i), @received, @due, @statusId, @adminUserId);

    DECLARE @appealId INT = SCOPE_IDENTITY();
    INSERT INTO dbo.AppealAssignments(AppealId, EmployeeId, AssignedByUserId, IsCurrent)
    VALUES(@appealId, @employeeId, @adminUserId, 1);

    INSERT INTO dbo.AppealStatusHistory(AppealId, StatusId, ChangedByUserId, Comment)
    VALUES(@appealId, @statusId, @adminUserId, N'Тестовая запись статуса');

    IF @statusId = @statusClosed
    BEGIN
        INSERT INTO dbo.OutgoingResponses(AppealId, ResponseNumber, ResponseDate, ResponseText, SignedByEmployeeId)
        VALUES(@appealId, CONCAT(N'OUT-', FORMAT(GETDATE(), 'yyyyMMdd'), '-', @i), DATEADD(DAY, 10, @received), N'Тестовый ответ заявителю', @employeeId);
    END

    SET @i += 1;
END
GO
