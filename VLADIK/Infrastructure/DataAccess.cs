using System;
using System.Collections.Generic;
using System.Configuration;
using System.Data;
using System.IO;
using System.Data.SqlClient;
using System.Linq;
using System.Security.Cryptography;
using VLADIK.Domain;

namespace VLADIK.Infrastructure
{
    public sealed class PasswordHasher
    {
        public byte[] CreateSalt()
        {
            var salt = new byte[16];
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(salt);
            }

            return salt;
        }

        public byte[] Hash(string password, byte[] salt)
        {
            using (var pbkdf2 = new Rfc2898DeriveBytes(password, salt, 10000))
            {
                return pbkdf2.GetBytes(32);
            }
        }
    }

    public sealed class DbConnectionFactory
    {
        private const string ConnectionFileName = "DatabaseConnection.txt";
        private const string ConnectionEnvVar = "VLADIK_DB_CONNECTION";

        public SqlConnection Create()
        {
            return new SqlConnection(ResolveConnectionString());
        }

        /// <summary>
        /// Порядок: файл DatabaseConnection.txt рядом с exe, переменная VLADIK_DB_CONNECTION, затем MainDb в конфигурации.
        /// </summary>
        public static string ResolveConnectionString()
        {
            var fromFile = TryReadConnectionFromFile(
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, ConnectionFileName));
            if (!string.IsNullOrWhiteSpace(fromFile))
            {
                return fromFile.Trim();
            }

            var fromEnv = Environment.GetEnvironmentVariable(ConnectionEnvVar);
            if (!string.IsNullOrWhiteSpace(fromEnv))
            {
                return fromEnv.Trim();
            }

            var fromConfig = ConfigurationManager.ConnectionStrings["MainDb"]?.ConnectionString;
            if (!string.IsNullOrWhiteSpace(fromConfig))
            {
                return fromConfig.Trim();
            }

            throw new InvalidOperationException(
                "Не задана строка подключения к БД. Укажите её одним из способов: " +
                "положите рядом с VLADIK.exe файл DatabaseConnection.txt (одна строка с connection string), " +
                "установите переменную окружения " + ConnectionEnvVar + ", " +
                "либо задайте connectionStrings/MainDb в App.config.");
        }

        private static string TryReadConnectionFromFile(string path)
        {
            if (!File.Exists(path))
            {
                return null;
            }

            foreach (var raw in File.ReadAllLines(path))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line.StartsWith("#", StringComparison.Ordinal))
                {
                    continue;
                }

                return line;
            }

            return null;
        }
    }

    public sealed class AuthRepository
    {
        private readonly DbConnectionFactory _factory;
        private readonly PasswordHasher _hasher;

        public AuthRepository(DbConnectionFactory factory, PasswordHasher hasher)
        {
            _factory = factory;
            _hasher = hasher;
        }

        public (bool isSuccess, int userId, string roleCode) Validate(string login, string password)
        {
            using (var con = _factory.Create())
            using (var cmd = new SqlCommand(@"
SELECT TOP(1) u.UserId, u.PasswordHash, u.PasswordSalt, r.Code
FROM dbo.Users u
JOIN dbo.UserRoles ur ON ur.UserId = u.UserId
JOIN dbo.Roles r ON r.RoleId = ur.RoleId
WHERE u.Login = @Login AND u.IsActive = 1;", con))
            {
                cmd.Parameters.AddWithValue("@Login", login);
                con.Open();
                using (var reader = cmd.ExecuteReader())
                {
                    if (!reader.Read())
                    {
                        return (false, 0, string.Empty);
                    }

                    var userId = reader.GetInt32(0);
                    var hash = (byte[])reader[1];
                    var salt = (byte[])reader[2];
                    var role = reader.GetString(3);
                    var passwordHash = _hasher.Hash(password, salt);
                    var ok = SlowEquals(hash, passwordHash);
                    return (ok, ok ? userId : 0, ok ? role : string.Empty);
                }
            }
        }

        public void EnsureDefaultAdmin()
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var countCmd = new SqlCommand("SELECT COUNT(1) FROM dbo.Users;", con, tx);
                        var count = (int)countCmd.ExecuteScalar();
                        if (count == 0)
                        {
                            var salt = _hasher.CreateSalt();
                            var hash = _hasher.Hash("admin123", salt);
                            var insertUser = new SqlCommand(@"
INSERT INTO dbo.Users(Login, PasswordHash, PasswordSalt, IsActive) 
VALUES(N'admin', @Hash, @Salt, 1);
SELECT SCOPE_IDENTITY();", con, tx);
                            insertUser.Parameters.Add("@Hash", SqlDbType.VarBinary, 256).Value = hash;
                            insertUser.Parameters.Add("@Salt", SqlDbType.VarBinary, 128).Value = salt;
                            var userId = Convert.ToInt32(insertUser.ExecuteScalar());

                            var roleCmd = new SqlCommand("SELECT RoleId FROM dbo.Roles WHERE Code = N'ADMIN';", con, tx);
                            var roleId = Convert.ToInt32(roleCmd.ExecuteScalar());

                            var bindCmd = new SqlCommand("INSERT INTO dbo.UserRoles(UserId, RoleId) VALUES(@UserId, @RoleId);", con, tx);
                            bindCmd.Parameters.AddWithValue("@UserId", userId);
                            bindCmd.Parameters.AddWithValue("@RoleId", roleId);
                            bindCmd.ExecuteNonQuery();
                        }

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public DataTable GetUsersWithRoles()
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT
    u.UserId,
    u.Login,
    r.Code AS RoleCode,
    u.IsActive,
    u.CreatedAt
FROM dbo.Users u
JOIN dbo.UserRoles ur ON ur.UserId = u.UserId
JOIN dbo.Roles r ON r.RoleId = ur.RoleId
ORDER BY u.Login;", con))
            {
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public void CreateUser(string login, string password, string roleCode, int createdByUserId)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var salt = _hasher.CreateSalt();
                        var hash = _hasher.Hash(password, salt);

                        var insertUser = new SqlCommand(@"
INSERT INTO dbo.Users(Login, PasswordHash, PasswordSalt, IsActive)
VALUES(@Login, @Hash, @Salt, 1);
SELECT SCOPE_IDENTITY();", con, tx);
                        insertUser.Parameters.AddWithValue("@Login", login);
                        insertUser.Parameters.Add("@Hash", SqlDbType.VarBinary, 256).Value = hash;
                        insertUser.Parameters.Add("@Salt", SqlDbType.VarBinary, 128).Value = salt;
                        var userId = Convert.ToInt32(insertUser.ExecuteScalar());

                        var roleIdCmd = new SqlCommand("SELECT RoleId FROM dbo.Roles WHERE Code = @Code;", con, tx);
                        roleIdCmd.Parameters.AddWithValue("@Code", roleCode);
                        var roleIdObj = roleIdCmd.ExecuteScalar();
                        if (roleIdObj == null) throw new InvalidOperationException("Роль не найдена: " + roleCode);
                        var roleId = Convert.ToInt32(roleIdObj);

                        var bind = new SqlCommand("INSERT INTO dbo.UserRoles(UserId, RoleId) VALUES(@UserId, @RoleId);", con, tx);
                        bind.Parameters.AddWithValue("@UserId", userId);
                        bind.Parameters.AddWithValue("@RoleId", roleId);
                        bind.ExecuteNonQuery();

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, N'CREATE', N'User', @EntityId, N'Создание пользователя');", con, tx);
                        audit.Parameters.AddWithValue("@UserId", createdByUserId);
                        audit.Parameters.AddWithValue("@EntityId", userId.ToString());
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void ResetUserPassword(int userId, string newPassword, int changedByUserId)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var salt = _hasher.CreateSalt();
                        var hash = _hasher.Hash(newPassword, salt);

                        var cmd = new SqlCommand(@"
UPDATE dbo.Users
SET PasswordHash = @Hash,
    PasswordSalt = @Salt
WHERE UserId = @UserId;", con, tx);
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.Add("@Hash", SqlDbType.VarBinary, 256).Value = hash;
                        cmd.Parameters.Add("@Salt", SqlDbType.VarBinary, 128).Value = salt;
                        cmd.ExecuteNonQuery();

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, N'RESET_PASSWORD', N'User', @EntityId, N'Сброс пароля');", con, tx);
                        audit.Parameters.AddWithValue("@UserId", changedByUserId);
                        audit.Parameters.AddWithValue("@EntityId", userId.ToString());
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void SetUserRole(int userId, string roleCode, int changedByUserId)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var roleIdCmd = new SqlCommand("SELECT RoleId FROM dbo.Roles WHERE Code = @Code;", con, tx);
                        roleIdCmd.Parameters.AddWithValue("@Code", roleCode);
                        var roleIdObj = roleIdCmd.ExecuteScalar();
                        if (roleIdObj == null) throw new InvalidOperationException("Роль не найдена: " + roleCode);
                        var roleId = Convert.ToInt32(roleIdObj);

                        var del = new SqlCommand("DELETE FROM dbo.UserRoles WHERE UserId = @UserId;", con, tx);
                        del.Parameters.AddWithValue("@UserId", userId);
                        del.ExecuteNonQuery();

                        var ins = new SqlCommand("INSERT INTO dbo.UserRoles(UserId, RoleId) VALUES(@UserId, @RoleId);", con, tx);
                        ins.Parameters.AddWithValue("@UserId", userId);
                        ins.Parameters.AddWithValue("@RoleId", roleId);
                        ins.ExecuteNonQuery();

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, N'CHANGE_ROLE', N'User', @EntityId, N'Изменение роли');", con, tx);
                        audit.Parameters.AddWithValue("@UserId", changedByUserId);
                        audit.Parameters.AddWithValue("@EntityId", userId.ToString());
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void SetUserActive(int userId, bool isActive, int changedByUserId)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var cmd = new SqlCommand(@"
UPDATE dbo.Users
SET IsActive = @IsActive
WHERE UserId = @UserId;", con, tx);
                        cmd.Parameters.AddWithValue("@UserId", userId);
                        cmd.Parameters.AddWithValue("@IsActive", isActive ? 1 : 0);
                        cmd.ExecuteNonQuery();

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, N'TOGGLE_ACTIVE', N'User', @EntityId, @Details);", con, tx);
                        audit.Parameters.AddWithValue("@UserId", changedByUserId);
                        audit.Parameters.AddWithValue("@EntityId", userId.ToString());
                        audit.Parameters.AddWithValue("@Details", isActive ? "Активирован" : "Заблокирован");
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        private static bool SlowEquals(byte[] a, byte[] b)
        {
            if (a.Length != b.Length) return false;
            var diff = 0;
            for (var i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }

            return diff == 0;
        }
    }

    public sealed class DirectoryRepository
    {
        private readonly DbConnectionFactory _factory;
        public DirectoryRepository(DbConnectionFactory factory) { _factory = factory; }

        public DataTable GetCitizens()
        {
            return QueryTable(@"
SELECT CitizenId,
       LastName,
       FirstName,
       MiddleName,
       FullName,
       Address,
       Phone,
       Email,
       BirthDate,
       PassportNumber
FROM dbo.Citizens
ORDER BY LastName, FirstName;");
        }

        public DataTable GetEmployees()
        {
            return QueryTable(@"
SELECT e.EmployeeId,
       e.LastName,
       e.FirstName,
       e.MiddleName,
       e.FullName,
       e.DepartmentId,
       e.PositionId,
       d.Name AS Department,
       p.Name AS Position,
       e.WorkPhone,
       e.Email
FROM dbo.Employees e
JOIN dbo.Departments d ON d.DepartmentId = e.DepartmentId
JOIN dbo.Positions p ON p.PositionId = e.PositionId
WHERE e.IsActive = 1
ORDER BY e.FullName;");
        }

        public DataTable GetTopics()
        {
            return QueryTable("SELECT TopicId, Name, DefaultDueDays FROM dbo.AppealTopics ORDER BY Name;");
        }

        public void AddCitizen(string lastName, string firstName, string middleName, string address, string phone, string email, DateTime? birthDate, string passportNumber, int userId)
        {
            var fullName = BuildFullName(lastName, firstName, middleName);
            ExecuteWithAudit(
                @"INSERT INTO dbo.Citizens(LastName, FirstName, MiddleName, FullName, Address, Phone, Email, BirthDate, PassportNumber)
                  VALUES(@LastName, @FirstName, @MiddleName, @FullName, @Address, @Phone, @Email, @BirthDate, @PassportNumber);
                  SELECT SCOPE_IDENTITY();",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@LastName", lastName);
                    cmd.Parameters.AddWithValue("@FirstName", firstName);
                    cmd.Parameters.AddWithValue("@MiddleName", (object)middleName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@FullName", fullName);
                    cmd.Parameters.AddWithValue("@Address", address);
                    cmd.Parameters.AddWithValue("@Phone", phone);
                    cmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@BirthDate", birthDate.HasValue ? (object)birthDate.Value.Date : DBNull.Value);
                    cmd.Parameters.AddWithValue("@PassportNumber", (object)passportNumber ?? DBNull.Value);
                },
                userId,
                "CREATE",
                "Citizen");
        }

        public void UpdateCitizen(int citizenId, string lastName, string firstName, string middleName, string address, string phone, string email, DateTime? birthDate, string passportNumber, int userId)
        {
            var fullName = BuildFullName(lastName, firstName, middleName);
            ExecuteWithAuditNonIdentity(
                @"UPDATE dbo.Citizens
                  SET LastName = @LastName,
                      FirstName = @FirstName,
                      MiddleName = @MiddleName,
                      FullName = @FullName,
                      Address = @Address,
                      Phone = @Phone,
                      Email = @Email,
                      BirthDate = @BirthDate,
                      PassportNumber = @PassportNumber
                  WHERE CitizenId = @CitizenId;",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@CitizenId", citizenId);
                    cmd.Parameters.AddWithValue("@LastName", lastName);
                    cmd.Parameters.AddWithValue("@FirstName", firstName);
                    cmd.Parameters.AddWithValue("@MiddleName", (object)middleName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@FullName", fullName);
                    cmd.Parameters.AddWithValue("@Address", address);
                    cmd.Parameters.AddWithValue("@Phone", phone);
                    cmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@BirthDate", birthDate.HasValue ? (object)birthDate.Value.Date : DBNull.Value);
                    cmd.Parameters.AddWithValue("@PassportNumber", (object)passportNumber ?? DBNull.Value);
                },
                userId,
                "UPDATE",
                "Citizen",
                citizenId.ToString());
        }

        public void DeleteCitizen(int citizenId, int userId)
        {
            ExecuteWithAuditNonIdentity(
                "DELETE FROM dbo.Citizens WHERE CitizenId = @CitizenId;",
                cmd => cmd.Parameters.AddWithValue("@CitizenId", citizenId),
                userId,
                "DELETE",
                "Citizen",
                citizenId.ToString());
        }

        public void AddTopic(string name, int dueDays, int userId)
        {
            ExecuteWithAudit(
                "INSERT INTO dbo.AppealTopics(Name, DefaultDueDays) VALUES(@Name, @DueDays); SELECT SCOPE_IDENTITY();",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@Name", name);
                    cmd.Parameters.AddWithValue("@DueDays", dueDays);
                },
                userId,
                "CREATE",
                "AppealTopic");
        }

        public void UpdateTopic(int topicId, string name, int dueDays, int userId)
        {
            ExecuteWithAuditNonIdentity(
                "UPDATE dbo.AppealTopics SET Name = @Name, DefaultDueDays = @DueDays WHERE TopicId = @TopicId;",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@TopicId", topicId);
                    cmd.Parameters.AddWithValue("@Name", name);
                    cmd.Parameters.AddWithValue("@DueDays", dueDays);
                },
                userId,
                "UPDATE",
                "AppealTopic",
                topicId.ToString());
        }

        public void DeleteTopic(int topicId, int userId)
        {
            ExecuteWithAuditNonIdentity(
                "DELETE FROM dbo.AppealTopics WHERE TopicId = @TopicId;",
                cmd => cmd.Parameters.AddWithValue("@TopicId", topicId),
                userId,
                "DELETE",
                "AppealTopic",
                topicId.ToString());
        }

        public void AddEmployee(string lastName, string firstName, string middleName, int departmentId, int positionId, string workPhone, string email, int userId)
        {
            var fullName = BuildFullName(lastName, firstName, middleName);
            ExecuteWithAudit(
                @"INSERT INTO dbo.Employees(LastName, FirstName, MiddleName, FullName, DepartmentId, PositionId, WorkPhone, Email, IsActive)
                  VALUES(@LastName, @FirstName, @MiddleName, @FullName, @DepartmentId, @PositionId, @WorkPhone, @Email, 1);
                  SELECT SCOPE_IDENTITY();",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@LastName", lastName);
                    cmd.Parameters.AddWithValue("@FirstName", firstName);
                    cmd.Parameters.AddWithValue("@MiddleName", (object)middleName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@FullName", fullName);
                    cmd.Parameters.AddWithValue("@DepartmentId", departmentId);
                    cmd.Parameters.AddWithValue("@PositionId", positionId);
                    cmd.Parameters.AddWithValue("@WorkPhone", (object)workPhone ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                },
                userId,
                "CREATE",
                "Employee");
        }

        public void DeactivateEmployee(int employeeId, int userId)
        {
            ExecuteWithAuditNonIdentity(
                "UPDATE dbo.Employees SET IsActive = 0 WHERE EmployeeId = @EmployeeId;",
                cmd => cmd.Parameters.AddWithValue("@EmployeeId", employeeId),
                userId,
                "DEACTIVATE",
                "Employee",
                employeeId.ToString());
        }

        public DataTable FindCitizenDuplicates(string phone, string email, string passportNumber, int? excludeCitizenId)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT TOP(20)
       CitizenId,
       LastName,
       FirstName,
       MiddleName,
       FullName,
       Address,
       Phone,
       Email,
       BirthDate,
       PassportNumber
FROM dbo.Citizens
WHERE
    ((@Phone IS NOT NULL AND Phone = @Phone)
     OR (@Email IS NOT NULL AND Email = @Email)
     OR (@PassportNumber IS NOT NULL AND PassportNumber = @PassportNumber))
    AND (@ExcludeCitizenId IS NULL OR CitizenId <> @ExcludeCitizenId)
ORDER BY CitizenId DESC;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@Phone", string.IsNullOrWhiteSpace(phone) ? (object)DBNull.Value : phone);
                da.SelectCommand.Parameters.AddWithValue("@Email", string.IsNullOrWhiteSpace(email) ? (object)DBNull.Value : email);
                da.SelectCommand.Parameters.AddWithValue("@PassportNumber", string.IsNullOrWhiteSpace(passportNumber) ? (object)DBNull.Value : passportNumber);
                da.SelectCommand.Parameters.AddWithValue("@ExcludeCitizenId", excludeCitizenId.HasValue ? (object)excludeCitizenId.Value : DBNull.Value);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public void UpdateEmployee(int employeeId, string lastName, string firstName, string middleName, int departmentId, int positionId, string workPhone, string email, int userId)
        {
            var fullName = BuildFullName(lastName, firstName, middleName);
            ExecuteWithAuditNonIdentity(
                @"UPDATE dbo.Employees
                  SET LastName = @LastName,
                      FirstName = @FirstName,
                      MiddleName = @MiddleName,
                      FullName = @FullName,
                      DepartmentId = @DepartmentId,
                      PositionId = @PositionId,
                      WorkPhone = @WorkPhone,
                      Email = @Email
                  WHERE EmployeeId = @EmployeeId;",
                cmd =>
                {
                    cmd.Parameters.AddWithValue("@EmployeeId", employeeId);
                    cmd.Parameters.AddWithValue("@LastName", lastName);
                    cmd.Parameters.AddWithValue("@FirstName", firstName);
                    cmd.Parameters.AddWithValue("@MiddleName", (object)middleName ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@FullName", fullName);
                    cmd.Parameters.AddWithValue("@DepartmentId", departmentId);
                    cmd.Parameters.AddWithValue("@PositionId", positionId);
                    cmd.Parameters.AddWithValue("@WorkPhone", (object)workPhone ?? DBNull.Value);
                    cmd.Parameters.AddWithValue("@Email", (object)email ?? DBNull.Value);
                },
                userId,
                "UPDATE",
                "Employee",
                employeeId.ToString());
        }

        public DataTable GetDepartments()
        {
            return QueryTable("SELECT DepartmentId, Name FROM dbo.Departments ORDER BY Name;");
        }

        public DataTable GetPositions()
        {
            return QueryTable("SELECT PositionId, Name FROM dbo.Positions ORDER BY Name;");
        }

        public void EnsureBaseDictionaries()
        {
            using (var con = _factory.Create())
            {
                con.Open();
                var sql = @"
IF NOT EXISTS(SELECT 1 FROM dbo.Departments) BEGIN
    INSERT INTO dbo.Departments(Name) VALUES(N'Общий отдел'), (N'Социальный отдел'), (N'ЖКХ отдел');
END
IF NOT EXISTS(SELECT 1 FROM dbo.Positions) BEGIN
    INSERT INTO dbo.Positions(Name) VALUES(N'Специалист'), (N'Ведущий специалист'), (N'Начальник отдела');
END";
                using (var cmd = new SqlCommand(sql, con))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public DataTable GetAuditLog(int topCount)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT TOP(@TopCount) a.CreatedAt, ISNULL(u.Login, N'Система') AS UserLogin, a.ActionType, a.EntityName, a.EntityId, a.Details
FROM dbo.AuditLog a
LEFT JOIN dbo.Users u ON u.UserId = a.UserId
ORDER BY a.CreatedAt DESC;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@TopCount", topCount);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        private DataTable QueryTable(string sql)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(sql, con))
            {
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        private void ExecuteWithAudit(string sql, Action<SqlCommand> fill, int userId, string action, string entity)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var cmd = new SqlCommand(sql, con, tx);
                        fill(cmd);
                        var id = Convert.ToInt32(cmd.ExecuteScalar());

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, @ActionType, @EntityName, @EntityId, N'Операция из WinForms');", con, tx);
                        audit.Parameters.AddWithValue("@UserId", userId);
                        audit.Parameters.AddWithValue("@ActionType", action);
                        audit.Parameters.AddWithValue("@EntityName", entity);
                        audit.Parameters.AddWithValue("@EntityId", id.ToString());
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        private void ExecuteWithAuditNonIdentity(string sql, Action<SqlCommand> fill, int userId, string action, string entity, string entityId)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var cmd = new SqlCommand(sql, con, tx);
                        fill(cmd);
                        cmd.ExecuteNonQuery();

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, @ActionType, @EntityName, @EntityId, N'Операция из WinForms');", con, tx);
                        audit.Parameters.AddWithValue("@UserId", userId);
                        audit.Parameters.AddWithValue("@ActionType", action);
                        audit.Parameters.AddWithValue("@EntityName", entity);
                        audit.Parameters.AddWithValue("@EntityId", entityId);
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        private static string BuildFullName(string lastName, string firstName, string middleName)
        {
            return string.Join(" ", new[] { lastName, firstName, middleName }.Where(v => !string.IsNullOrWhiteSpace(v))).Trim();
        }
    }

    public sealed class AppealRepository
    {
        private readonly DbConnectionFactory _factory;
        public AppealRepository(DbConnectionFactory factory) { _factory = factory; }

        public DataTable GetAppealStatuses()
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT Code, Name
FROM dbo.AppealStatuses
ORDER BY CASE Code WHEN N'NEW' THEN 1 WHEN N'IN_PROGRESS' THEN 2 WHEN N'CLOSED' THEN 3 ELSE 9 END;", con))
            {
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public DataTable GetAppeals()
        {
            return QueryTable(@"
SELECT a.AppealId,
       c.FullName AS Citizen,
       t.Name AS Topic,
       a.ReceivedDate,
       a.DueDate,
       s.Name AS Status,
       e.FullName AS AssignedEmployee,
       CASE WHEN a.DueDate < CAST(GETDATE() AS DATE) AND s.Code <> N'CLOSED' THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsOverdue
FROM dbo.Appeals a
JOIN dbo.Citizens c ON c.CitizenId = a.CitizenId
JOIN dbo.AppealTopics t ON t.TopicId = a.TopicId
JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId
LEFT JOIN dbo.AppealAssignments aa ON aa.AppealId = a.AppealId AND aa.IsCurrent = 1
LEFT JOIN dbo.Employees e ON e.EmployeeId = aa.EmployeeId
ORDER BY a.ReceivedDate DESC;");
        }

        public DataTable GetAppealStatusHistory(int appealId)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT h.ChangedAt, s.Name AS StatusName, u.Login AS ChangedBy, h.Comment
FROM dbo.AppealStatusHistory h
JOIN dbo.AppealStatuses s ON s.StatusId = h.StatusId
LEFT JOIN dbo.Users u ON u.UserId = h.ChangedByUserId
WHERE h.AppealId = @AppealId
ORDER BY h.ChangedAt DESC;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@AppealId", appealId);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public DataTable GetAppealAttachments(int appealId)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT AttachmentId, FileName, FilePath, UploadedAt
FROM dbo.Attachments
WHERE AppealId = @AppealId
ORDER BY UploadedAt DESC;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@AppealId", appealId);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public void AddAttachment(int appealId, string fileName, string filePath, int userId)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var insert = new SqlCommand(@"
INSERT INTO dbo.Attachments(AppealId, FileName, FilePath)
VALUES(@AppealId, @FileName, @FilePath);
SELECT SCOPE_IDENTITY();", con, tx);
                        insert.Parameters.AddWithValue("@AppealId", appealId);
                        insert.Parameters.AddWithValue("@FileName", fileName);
                        insert.Parameters.AddWithValue("@FilePath", filePath);
                        var id = Convert.ToInt32(insert.ExecuteScalar());

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, N'ATTACH', N'Attachment', @EntityId, N'Добавлено вложение к обращению');", con, tx);
                        audit.Parameters.AddWithValue("@UserId", userId);
                        audit.Parameters.AddWithValue("@EntityId", id.ToString());
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void RegisterAppeal(int citizenId, int topicId, string description, DateTime receivedDate, int assignedEmployeeId, int userId)
        {
            using (var con = _factory.Create())
            using (var cmd = new SqlCommand("dbo.sp_RegisterAppeal", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@CitizenId", citizenId);
                cmd.Parameters.AddWithValue("@TopicId", topicId);
                cmd.Parameters.AddWithValue("@Description", description);
                cmd.Parameters.AddWithValue("@ReceivedDate", receivedDate.Date);
                cmd.Parameters.AddWithValue("@AssignedEmployeeId", assignedEmployeeId);
                cmd.Parameters.AddWithValue("@CreatedByUserId", userId);
                con.Open();
                cmd.ExecuteScalar();
            }
        }

        public void CloseAppeal(int appealId, string responseNumber, DateTime responseDate, string responseText, int signedByEmployeeId, int userId)
        {
            using (var con = _factory.Create())
            using (var cmd = new SqlCommand("dbo.sp_CloseAppeal", con))
            {
                cmd.CommandType = CommandType.StoredProcedure;
                cmd.Parameters.AddWithValue("@AppealId", appealId);
                cmd.Parameters.AddWithValue("@ResponseNumber", responseNumber);
                cmd.Parameters.AddWithValue("@ResponseDate", responseDate.Date);
                cmd.Parameters.AddWithValue("@ResponseText", responseText);
                cmd.Parameters.AddWithValue("@SignedByEmployeeId", signedByEmployeeId);
                cmd.Parameters.AddWithValue("@ChangedByUserId", userId);
                con.Open();
                cmd.ExecuteNonQuery();
            }
        }

        public void DeleteAppeal(int appealId, int userId)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        ExecuteDelete(con, tx, "DELETE FROM dbo.Attachments WHERE AppealId = @AppealId;", appealId);
                        ExecuteDelete(con, tx, "DELETE FROM dbo.AppealStatusHistory WHERE AppealId = @AppealId;", appealId);
                        ExecuteDelete(con, tx, "DELETE FROM dbo.AppealAssignments WHERE AppealId = @AppealId;", appealId);
                        ExecuteDelete(con, tx, "DELETE FROM dbo.OutgoingResponses WHERE AppealId = @AppealId;", appealId);
                        ExecuteDelete(con, tx, "DELETE FROM dbo.Appeals WHERE AppealId = @AppealId;", appealId);

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, N'DELETE', N'Appeal', @EntityId, N'Удаление обращения');", con, tx);
                        audit.Parameters.AddWithValue("@UserId", userId);
                        audit.Parameters.AddWithValue("@EntityId", appealId.ToString());
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public DataTable GetExecutionSummary(DateTime from, DateTime to)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT s.Name AS Status,
       COUNT(1) AS TotalCount,
       SUM(CASE WHEN a.DueDate < CAST(GETDATE() AS DATE) AND s.Code <> N'CLOSED' THEN 1 ELSE 0 END) AS OverdueCount
FROM dbo.Appeals a
JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId
WHERE a.ReceivedDate BETWEEN @FromDate AND @ToDate
GROUP BY s.Name
ORDER BY s.Name;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@FromDate", from.Date);
                da.SelectCommand.Parameters.AddWithValue("@ToDate", to.Date);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public DataTable GetJournal(DateTime from, DateTime to)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT a.AppealId,
       a.ReceivedDate,
       c.FullName AS CitizenFullName,
       t.Name AS TopicName,
       a.DueDate,
       s.Name AS StatusName,
       ISNULL(e.FullName, N'Не назначен') AS AssignedEmployee,
       CASE WHEN a.DueDate < CAST(GETDATE() AS DATE) AND s.Code <> N'CLOSED' THEN CAST(1 AS BIT) ELSE CAST(0 AS BIT) END AS IsOverdue
FROM dbo.Appeals a
JOIN dbo.Citizens c ON c.CitizenId = a.CitizenId
JOIN dbo.AppealTopics t ON t.TopicId = a.TopicId
JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId
LEFT JOIN dbo.AppealAssignments aa ON aa.AppealId = a.AppealId AND aa.IsCurrent = 1
LEFT JOIN dbo.Employees e ON e.EmployeeId = aa.EmployeeId
WHERE a.ReceivedDate BETWEEN @FromDate AND @ToDate
ORDER BY a.ReceivedDate DESC;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@FromDate", from.Date);
                da.SelectCommand.Parameters.AddWithValue("@ToDate", to.Date);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public DataTable GetAppealDetails(int appealId)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT
    a.AppealId,
    c.FullName AS CitizenFullName,
    t.Name AS TopicName,
    a.Description,
    a.ReceivedDate,
    a.DueDate,
    s.Code AS StatusCode,
    s.Name AS StatusName,
    aa.EmployeeId AS AssignedEmployeeId,
    e.FullName AS AssignedEmployeeFullName,
    r.ResponseNumber,
    r.ResponseDate,
    r.ResponseText
FROM dbo.Appeals a
JOIN dbo.Citizens c ON c.CitizenId = a.CitizenId
JOIN dbo.AppealTopics t ON t.TopicId = a.TopicId
JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId
LEFT JOIN dbo.AppealAssignments aa ON aa.AppealId = a.AppealId AND aa.IsCurrent = 1
LEFT JOIN dbo.Employees e ON e.EmployeeId = aa.EmployeeId
LEFT JOIN dbo.OutgoingResponses r ON r.AppealId = a.AppealId
WHERE a.AppealId = @AppealId;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@AppealId", appealId);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public void ChangeAppealStatus(int appealId, string newStatusCode, string comment, int userId)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var statusIdCmd = new SqlCommand("SELECT StatusId FROM dbo.AppealStatuses WHERE Code = @Code;", con, tx);
                        statusIdCmd.Parameters.AddWithValue("@Code", newStatusCode);
                        var statusIdObj = statusIdCmd.ExecuteScalar();
                        if (statusIdObj == null) throw new InvalidOperationException("Статус не найден.");
                        var statusId = Convert.ToInt32(statusIdObj);

                        var update = new SqlCommand(@"
UPDATE dbo.Appeals
SET StatusId = @StatusId,
    UpdatedAt = SYSUTCDATETIME()
WHERE AppealId = @AppealId;", con, tx);
                        update.Parameters.AddWithValue("@StatusId", statusId);
                        update.Parameters.AddWithValue("@AppealId", appealId);
                        update.ExecuteNonQuery();

                        var history = new SqlCommand(@"
INSERT INTO dbo.AppealStatusHistory(AppealId, StatusId, ChangedByUserId, Comment)
VALUES(@AppealId, @StatusId, @ChangedByUserId, @Comment);", con, tx);
                        history.Parameters.AddWithValue("@AppealId", appealId);
                        history.Parameters.AddWithValue("@StatusId", statusId);
                        history.Parameters.AddWithValue("@ChangedByUserId", userId);
                        history.Parameters.AddWithValue("@Comment", string.IsNullOrWhiteSpace(comment) ? (object)DBNull.Value : comment);
                        history.ExecuteNonQuery();

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, N'STATUS', N'Appeal', @EntityId, @Details);", con, tx);
                        audit.Parameters.AddWithValue("@UserId", userId);
                        audit.Parameters.AddWithValue("@EntityId", appealId.ToString());
                        audit.Parameters.AddWithValue("@Details", "Изменение статуса: " + newStatusCode);
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public void AssignAppealToEmployee(int appealId, int employeeId, int userId)
        {
            using (var con = _factory.Create())
            {
                con.Open();
                using (var tx = con.BeginTransaction())
                {
                    try
                    {
                        var deactivate = new SqlCommand(@"
UPDATE dbo.AppealAssignments
SET IsCurrent = 0
WHERE AppealId = @AppealId AND IsCurrent = 1;", con, tx);
                        deactivate.Parameters.AddWithValue("@AppealId", appealId);
                        deactivate.ExecuteNonQuery();

                        var insert = new SqlCommand(@"
INSERT INTO dbo.AppealAssignments(AppealId, EmployeeId, AssignedByUserId, AssignedAt, IsCurrent)
VALUES(@AppealId, @EmployeeId, @AssignedByUserId, SYSUTCDATETIME(), 1);", con, tx);
                        insert.Parameters.AddWithValue("@AppealId", appealId);
                        insert.Parameters.AddWithValue("@EmployeeId", employeeId);
                        insert.Parameters.AddWithValue("@AssignedByUserId", userId);
                        insert.ExecuteNonQuery();

                        var audit = new SqlCommand(@"
INSERT INTO dbo.AuditLog(UserId, ActionType, EntityName, EntityId, Details)
VALUES(@UserId, N'ASSIGN', N'Appeal', @EntityId, N'Назначен исполнитель');", con, tx);
                        audit.Parameters.AddWithValue("@UserId", userId);
                        audit.Parameters.AddWithValue("@EntityId", appealId.ToString());
                        audit.ExecuteNonQuery();

                        tx.Commit();
                    }
                    catch
                    {
                        tx.Rollback();
                        throw;
                    }
                }
            }
        }

        public DataTable GetReportByTopic(DateTime from, DateTime to)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT t.Name AS TopicName,
       COUNT(1) AS TotalAppeals,
       AVG(CAST(DATEDIFF(DAY, a.ReceivedDate, ISNULL(r.ResponseDate, GETDATE())) AS FLOAT)) AS AvgProcessingDays,
       SUM(CASE WHEN a.DueDate < CAST(GETDATE() AS DATE) AND s.Code <> N'CLOSED' THEN 1 ELSE 0 END) AS OverdueCount
FROM dbo.Appeals a
JOIN dbo.AppealTopics t ON t.TopicId = a.TopicId
JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId
LEFT JOIN dbo.OutgoingResponses r ON r.AppealId = a.AppealId
WHERE a.ReceivedDate BETWEEN @FromDate AND @ToDate
GROUP BY t.Name
ORDER BY TotalAppeals DESC;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@FromDate", from.Date);
                da.SelectCommand.Parameters.AddWithValue("@ToDate", to.Date);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public DataTable GetReportByDepartment(DateTime from, DateTime to)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT d.Name AS DepartmentName,
       COUNT(DISTINCT a.AppealId) AS TotalAppeals,
       SUM(CASE WHEN s.Code = N'CLOSED' THEN 1 ELSE 0 END) AS ClosedAppeals,
       SUM(CASE WHEN a.DueDate < CAST(GETDATE() AS DATE) AND s.Code <> N'CLOSED' THEN 1 ELSE 0 END) AS OverdueAppeals
FROM dbo.Appeals a
LEFT JOIN dbo.AppealAssignments aa ON aa.AppealId = a.AppealId AND aa.IsCurrent = 1
LEFT JOIN dbo.Employees e ON e.EmployeeId = aa.EmployeeId
LEFT JOIN dbo.Departments d ON d.DepartmentId = e.DepartmentId
JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId
WHERE a.ReceivedDate BETWEEN @FromDate AND @ToDate
GROUP BY d.Name
ORDER BY TotalAppeals DESC;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@FromDate", from.Date);
                da.SelectCommand.Parameters.AddWithValue("@ToDate", to.Date);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public DataTable GetReportOverdueDetailed(DateTime from, DateTime to)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT a.AppealId,
       c.FullName AS CitizenFullName,
       t.Name AS TopicName,
       a.ReceivedDate,
       a.DueDate,
       DATEDIFF(DAY, a.DueDate, CAST(GETDATE() AS DATE)) AS DelayDays,
       ISNULL(e.FullName, N'Не назначен') AS AssignedEmployee
FROM dbo.Appeals a
JOIN dbo.Citizens c ON c.CitizenId = a.CitizenId
JOIN dbo.AppealTopics t ON t.TopicId = a.TopicId
JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId
LEFT JOIN dbo.AppealAssignments aa ON aa.AppealId = a.AppealId AND aa.IsCurrent = 1
LEFT JOIN dbo.Employees e ON e.EmployeeId = aa.EmployeeId
WHERE a.ReceivedDate BETWEEN @FromDate AND @ToDate
  AND a.DueDate < CAST(GETDATE() AS DATE)
  AND s.Code <> N'CLOSED'
ORDER BY DelayDays DESC;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@FromDate", from.Date);
                da.SelectCommand.Parameters.AddWithValue("@ToDate", to.Date);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public DataTable GetReportMonthlyTrend(DateTime from, DateTime to)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT FORMAT(a.ReceivedDate, 'yyyy-MM') AS PeriodMonth,
       COUNT(1) AS TotalAppeals,
       SUM(CASE WHEN s.Code = N'CLOSED' THEN 1 ELSE 0 END) AS ClosedAppeals,
       SUM(CASE WHEN a.DueDate < CAST(GETDATE() AS DATE) AND s.Code <> N'CLOSED' THEN 1 ELSE 0 END) AS OverdueAppeals
FROM dbo.Appeals a
JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId
WHERE a.ReceivedDate BETWEEN @FromDate AND @ToDate
GROUP BY FORMAT(a.ReceivedDate, 'yyyy-MM')
ORDER BY PeriodMonth;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@FromDate", from.Date);
                da.SelectCommand.Parameters.AddWithValue("@ToDate", to.Date);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public DataTable GetDashboardMetrics()
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT
    (SELECT COUNT(1) FROM dbo.Appeals) AS TotalAppeals,
    (SELECT COUNT(1) FROM dbo.Appeals a JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId WHERE s.Code = N'IN_PROGRESS') AS InProgressAppeals,
    (SELECT COUNT(1) FROM dbo.Appeals a JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId WHERE s.Code = N'CLOSED') AS ClosedAppeals,
    (SELECT COUNT(1) FROM dbo.Appeals a JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId WHERE a.DueDate < CAST(GETDATE() AS DATE) AND s.Code <> N'CLOSED') AS OverdueAppeals,
    (SELECT COUNT(1) FROM dbo.Citizens) AS CitizensCount,
    (SELECT COUNT(1) FROM dbo.Employees WHERE IsActive = 1) AS ActiveEmployees;", con))
            {
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        public DataTable GetAppealsForPrint(DateTime from, DateTime to)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(@"
SELECT c.FullName AS CitizenFullName,
       t.Name AS TopicName,
       a.ReceivedDate,
       a.DueDate,
       s.Name AS StatusName,
       ISNULL(e.FullName, N'Не назначен') AS AssignedEmployee
FROM dbo.Appeals a
JOIN dbo.Citizens c ON c.CitizenId = a.CitizenId
JOIN dbo.AppealTopics t ON t.TopicId = a.TopicId
JOIN dbo.AppealStatuses s ON s.StatusId = a.StatusId
LEFT JOIN dbo.AppealAssignments aa ON aa.AppealId = a.AppealId AND aa.IsCurrent = 1
LEFT JOIN dbo.Employees e ON e.EmployeeId = aa.EmployeeId
WHERE a.ReceivedDate BETWEEN @FromDate AND @ToDate
ORDER BY a.ReceivedDate DESC;", con))
            {
                da.SelectCommand.Parameters.AddWithValue("@FromDate", from.Date);
                da.SelectCommand.Parameters.AddWithValue("@ToDate", to.Date);
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        private DataTable QueryTable(string sql)
        {
            using (var con = _factory.Create())
            using (var da = new SqlDataAdapter(sql, con))
            {
                var table = new DataTable();
                da.Fill(table);
                return table;
            }
        }

        private static void ExecuteDelete(SqlConnection con, SqlTransaction tx, string sql, int appealId)
        {
            using (var cmd = new SqlCommand(sql, con, tx))
            {
                cmd.Parameters.AddWithValue("@AppealId", appealId);
                cmd.ExecuteNonQuery();
            }
        }
    }

    public sealed class DatabaseInitializer
    {
        private readonly DbConnectionFactory _factory;

        public DatabaseInitializer(DbConnectionFactory factory)
        {
            _factory = factory;
        }

        public bool IsInitialized()
        {
            using (var con = _factory.Create())
            using (var cmd = new SqlCommand("SELECT OBJECT_ID('dbo.Users');", con))
            {
                con.Open();
                var result = cmd.ExecuteScalar();
                return result != DBNull.Value && result != null;
            }
        }

        public void EnsureExtendedSchema()
        {
            using (var con = _factory.Create())
            {
                con.Open();
                var sql = @"
IF COL_LENGTH('dbo.Citizens', 'LastName') IS NULL ALTER TABLE dbo.Citizens ADD LastName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Citizens', 'FirstName') IS NULL ALTER TABLE dbo.Citizens ADD FirstName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Citizens', 'MiddleName') IS NULL ALTER TABLE dbo.Citizens ADD MiddleName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Citizens', 'Email') IS NULL ALTER TABLE dbo.Citizens ADD Email NVARCHAR(150) NULL;
IF COL_LENGTH('dbo.Citizens', 'BirthDate') IS NULL ALTER TABLE dbo.Citizens ADD BirthDate DATE NULL;
IF COL_LENGTH('dbo.Citizens', 'PassportNumber') IS NULL ALTER TABLE dbo.Citizens ADD PassportNumber NVARCHAR(20) NULL;

IF COL_LENGTH('dbo.Employees', 'LastName') IS NULL ALTER TABLE dbo.Employees ADD LastName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Employees', 'FirstName') IS NULL ALTER TABLE dbo.Employees ADD FirstName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Employees', 'MiddleName') IS NULL ALTER TABLE dbo.Employees ADD MiddleName NVARCHAR(100) NULL;
IF COL_LENGTH('dbo.Employees', 'WorkPhone') IS NULL ALTER TABLE dbo.Employees ADD WorkPhone NVARCHAR(50) NULL;
IF COL_LENGTH('dbo.Employees', 'Email') IS NULL ALTER TABLE dbo.Employees ADD Email NVARCHAR(150) NULL;

UPDATE dbo.Citizens
SET LastName = ISNULL(LastName, FullName),
    FirstName = ISNULL(FirstName, N''),
    MiddleName = ISNULL(MiddleName, N'')
WHERE LastName IS NULL;

UPDATE dbo.Employees
SET LastName = ISNULL(LastName, FullName),
    FirstName = ISNULL(FirstName, N''),
    MiddleName = ISNULL(MiddleName, N'')
WHERE LastName IS NULL;";
                using (var cmd = new SqlCommand(sql, con))
                {
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}
