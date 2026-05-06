USE HRMS_PayrollDb;
GO

BEGIN TRANSACTION;

-- Diagnostic: payroll details use GUIDs internally; this shows whether each row
-- resolves by employee GUID and what code belongs to that employee.
SELECT TOP (5)
    epd.EmployeeId,
    e.Id AS MatchByGuid,
    e.EmployeeCode AS MatchedEmployeeCode,
    LTRIM(RTRIM(CONCAT(e.FirstName, ' ', e.LastName))) AS MatchedEmployeeName
FROM dbo.EmployeePayrollDetails epd
LEFT JOIN HRMS_EmployeeDb.dbo.Employees e ON epd.EmployeeId = e.Id
ORDER BY epd.CreatedAt DESC;

-- Broken rows: these are the ones that cannot be resolved by GUID.
SELECT TOP (10)
    epd.EmployeeId,
    e.Id AS MatchByGuid
FROM dbo.EmployeePayrollDetails epd
LEFT JOIN HRMS_EmployeeDb.dbo.Employees e ON epd.EmployeeId = e.Id
WHERE e.Id IS NULL;

-- Backfill the payroll-local employee snapshot cache from the Employee service DB.
MERGE dbo.PayrollEmployeeSnapshots AS target
USING (
    SELECT
        e.Id AS EmployeeId,
        e.EmployeeCode,
        LTRIM(RTRIM(CONCAT(e.FirstName, ' ', e.LastName))) AS FullName,
        e.Email,
        e.Department
    FROM HRMS_EmployeeDb.dbo.Employees e
    WHERE ISNULL(e.IsDeleted, 0) = 0
) AS source
ON target.EmployeeId = source.EmployeeId
WHEN MATCHED THEN
    UPDATE SET
        EmployeeCode = source.EmployeeCode,
        FullName = source.FullName,
        Email = source.Email,
        Department = source.Department,
        UpdatedAt = SYSUTCDATETIME()
WHEN NOT MATCHED BY TARGET THEN
    INSERT (EmployeeId, EmployeeCode, FullName, Email, Department, CreatedAt)
    VALUES (source.EmployeeId, source.EmployeeCode, source.FullName, source.Email, source.Department, SYSUTCDATETIME());

-- Backfill existing payroll details from the snapshot cache using the GUID key.
UPDATE epd
SET
    EmployeeCode = pes.EmployeeCode,
    EmployeeFullName = pes.FullName
FROM dbo.EmployeePayrollDetails epd
JOIN dbo.PayrollEmployeeSnapshots pes ON epd.EmployeeId = pes.EmployeeId
WHERE
    (epd.EmployeeCode IS NULL OR epd.EmployeeCode = ''
     OR epd.EmployeeFullName IS NULL OR epd.EmployeeFullName = '');

COMMIT TRANSACTION;

SELECT TOP (50)
    epd.EmployeeId,
    epd.EmployeeCode,
    epd.EmployeeFullName
FROM dbo.EmployeePayrollDetails epd
ORDER BY epd.CreatedAt DESC;
