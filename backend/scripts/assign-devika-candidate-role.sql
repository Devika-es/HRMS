USE HRMS_IdentityDb;
GO

BEGIN TRANSACTION;

DECLARE @UserId uniqueidentifier;
DECLARE @RoleId uniqueidentifier;

SELECT TOP 1 @UserId = Id
FROM dbo.Users
WHERE Email = 'devikaes@gmail.com';

SELECT TOP 1 @RoleId = Id
FROM dbo.Roles
WHERE Name = 'Candidate';

IF @UserId IS NULL
BEGIN
    ROLLBACK TRANSACTION;
    THROW 51000, 'User devikaes@gmail.com was not found.', 1;
END;

IF @RoleId IS NULL
BEGIN
    ROLLBACK TRANSACTION;
    THROW 51001, 'Candidate role was not found.', 1;
END;

IF NOT EXISTS (
    SELECT 1
    FROM dbo.UserRoles
    WHERE UserId = @UserId
      AND RoleId = @RoleId
)
BEGIN
    INSERT INTO dbo.UserRoles (UserId, RoleId)
    VALUES (@UserId, @RoleId);
END;

COMMIT TRANSACTION;

SELECT u.Email, r.Name AS Role
FROM dbo.Users u
JOIN dbo.UserRoles ur ON u.Id = ur.UserId
JOIN dbo.Roles r ON ur.RoleId = r.Id
WHERE u.Email = 'devikaes@gmail.com';
