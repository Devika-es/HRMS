USE HRMS_IdentityDb;
GO

BEGIN TRANSACTION;

DECLARE @SuperAdminRoleId uniqueidentifier = (SELECT TOP 1 Id FROM dbo.Roles WHERE Name = 'SuperAdmin');
DECLARE @HRManagerRoleId uniqueidentifier = (SELECT TOP 1 Id FROM dbo.Roles WHERE Name = 'HRManager');

IF @SuperAdminRoleId IS NULL OR @HRManagerRoleId IS NULL
BEGIN
    ROLLBACK TRANSACTION;
    THROW 51000, 'Required roles SuperAdmin and HRManager must exist before cleanup.', 1;
END;

UPDATE ur
SET RoleId = @SuperAdminRoleId
FROM dbo.UserRoles ur
JOIN dbo.Users u ON u.Id = ur.UserId
WHERE u.Email = 'arjun.krishnamurthy@peoplecore.in';

UPDATE ur
SET RoleId = @HRManagerRoleId
FROM dbo.UserRoles ur
JOIN dbo.Users u ON u.Id = ur.UserId
WHERE u.Email IN ('deepa.iyer@peoplecore.in', 'anita.hr@peoplecore.com');

DELETE ur
FROM dbo.UserRoles ur
JOIN dbo.Roles r ON r.Id = ur.RoleId
WHERE r.Name IN ('SystemAdmin', 'HRExecutive', 'FinanceManager', 'Manager', 'HRStaff');

DELETE FROM dbo.Roles
WHERE Name IN ('SystemAdmin', 'HRExecutive', 'FinanceManager', 'Manager', 'HRStaff');

COMMIT TRANSACTION;

SELECT Name FROM dbo.Roles ORDER BY Name;
