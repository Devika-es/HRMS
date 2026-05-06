using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Payroll.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RepairPayrollRunLinkageAndConstraints : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                SET QUOTED_IDENTIFIER ON;
                SET ANSI_NULLS ON;
                SET ANSI_PADDING ON;
                SET ANSI_WARNINGS ON;
                SET ARITHABORT ON;
                SET CONCAT_NULL_YIELDS_NULL ON;
                SET NUMERIC_ROUNDABORT OFF;

                IF EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_PayrollRuns_Period_PayGroup_Unique'
                      AND object_id = OBJECT_ID('PayrollRuns')
                )
                DROP INDEX IX_PayrollRuns_Period_PayGroup_Unique ON PayrollRuns;

                IF EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_EmployeePayrollDetails_RunId_EmployeeId'
                      AND object_id = OBJECT_ID('EmployeePayrollDetails')
                )
                DROP INDEX IX_EmployeePayrollDetails_RunId_EmployeeId ON EmployeePayrollDetails;

                -- Only alter if still nvarchar(max) (migration 20260501000002 may have already done this)
                IF EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID('PayrollRuns')
                      AND name = 'Period'
                      AND max_length = -1  -- -1 means nvarchar(max)
                )
                BEGIN
                    ALTER TABLE PayrollRuns ALTER COLUMN Period nvarchar(10) NOT NULL;
                END

                IF EXISTS (
                    SELECT 1 FROM sys.columns
                    WHERE object_id = OBJECT_ID('PayrollRuns')
                      AND name = 'PayGroup'
                      AND max_length = -1
                )
                BEGIN
                    ALTER TABLE PayrollRuns ALTER COLUMN PayGroup nvarchar(100) NOT NULL;
                END

                ;WITH DuplicateGroups AS (
                    SELECT Period, PayGroup
                    FROM PayrollRuns
                    WHERE IsDeleted = 0
                    GROUP BY Period, PayGroup
                    HAVING COUNT(*) > 1
                ),
                RankedRuns AS (
                    SELECT pr.*,
                           ROW_NUMBER() OVER (
                               PARTITION BY pr.Period, pr.PayGroup
                               ORDER BY pr.CreatedAt DESC
                           ) AS rn
                    FROM PayrollRuns pr
                    INNER JOIN DuplicateGroups dg
                        ON dg.Period = pr.Period AND dg.PayGroup = pr.PayGroup
                    WHERE pr.IsDeleted = 0
                ),
                Winners AS (
                    SELECT Id, Period, PayGroup
                    FROM RankedRuns
                    WHERE rn = 1
                ),
                Sources AS (
                    SELECT w.Id AS WinnerRunId,
                           src.Id AS SourceRunId
                    FROM Winners w
                    CROSS APPLY (
                        SELECT TOP (1) pr.Id
                        FROM PayrollRuns pr
                        WHERE pr.Period = w.Period
                          AND pr.PayGroup = w.PayGroup
                          AND pr.IsDeleted = 0
                          AND EXISTS (
                              SELECT 1
                              FROM EmployeePayrollDetails epd
                              WHERE epd.RunId = pr.Id AND epd.IsDeleted = 0
                          )
                        ORDER BY pr.CreatedAt DESC
                    ) src
                    WHERE NOT EXISTS (
                        SELECT 1
                        FROM EmployeePayrollDetails epd
                        WHERE epd.RunId = w.Id AND epd.IsDeleted = 0
                    )
                )
                INSERT INTO EmployeePayrollDetails (
                    Id, RunId, EmployeeId, GrossSalary, TotalDeductions, NetPay,
                    LOPDays, PFEmployee, PFEmployer, ESIEmployee, ESIEmployer, TDS,
                    LoanDeduction, ReimbursementTotal, PayslipUrl,
                    EmployeeCode, EmployeeFullName, CreatedAt, CreatedBy, IsDeleted
                )
                SELECT NEWID(), s.WinnerRunId, epd.EmployeeId, epd.GrossSalary,
                       epd.TotalDeductions, epd.NetPay, epd.LOPDays,
                       epd.PFEmployee, epd.PFEmployer, epd.ESIEmployee, epd.ESIEmployer,
                       epd.TDS, epd.LoanDeduction, epd.ReimbursementTotal, epd.PayslipUrl,
                       epd.EmployeeCode, epd.EmployeeFullName, SYSUTCDATETIME(),
                       epd.CreatedBy, 0
                FROM Sources s
                INNER JOIN EmployeePayrollDetails epd
                    ON epd.RunId = s.SourceRunId AND epd.IsDeleted = 0;

                ;WITH DetailDuplicates AS (
                    SELECT Id,
                           ROW_NUMBER() OVER (
                               PARTITION BY RunId, EmployeeId
                               ORDER BY CreatedAt DESC
                           ) AS rn
                    FROM EmployeePayrollDetails
                    WHERE IsDeleted = 0
                )
                UPDATE epd
                SET IsDeleted = 1
                FROM EmployeePayrollDetails epd
                INNER JOIN DetailDuplicates dd ON dd.Id = epd.Id
                WHERE dd.rn > 1;

                ;WITH DuplicateGroups AS (
                    SELECT Period, PayGroup
                    FROM PayrollRuns
                    WHERE IsDeleted = 0
                    GROUP BY Period, PayGroup
                    HAVING COUNT(*) > 1
                ),
                RankedRuns AS (
                    SELECT pr.Id,
                           ROW_NUMBER() OVER (
                               PARTITION BY pr.Period, pr.PayGroup
                               ORDER BY pr.CreatedAt DESC
                           ) AS rn
                    FROM PayrollRuns pr
                    INNER JOIN DuplicateGroups dg
                        ON dg.Period = pr.Period AND dg.PayGroup = pr.PayGroup
                    WHERE pr.IsDeleted = 0
                )
                UPDATE epd
                SET IsDeleted = 1
                FROM EmployeePayrollDetails epd
                INNER JOIN RankedRuns rr ON rr.Id = epd.RunId
                WHERE rr.rn > 1;

                ;WITH DuplicateGroups AS (
                    SELECT Period, PayGroup
                    FROM PayrollRuns
                    WHERE IsDeleted = 0
                    GROUP BY Period, PayGroup
                    HAVING COUNT(*) > 1
                ),
                RankedRuns AS (
                    SELECT pr.Id,
                           ROW_NUMBER() OVER (
                               PARTITION BY pr.Period, pr.PayGroup
                               ORDER BY pr.CreatedAt DESC
                           ) AS rn
                    FROM PayrollRuns pr
                    INNER JOIN DuplicateGroups dg
                        ON dg.Period = pr.Period AND dg.PayGroup = pr.PayGroup
                    WHERE pr.IsDeleted = 0
                )
                UPDATE pr
                SET IsDeleted = 1
                FROM PayrollRuns pr
                INNER JOIN RankedRuns rr ON rr.Id = pr.Id
                WHERE rr.rn > 1;

                UPDATE pr
                SET TotalGross = ISNULL(agg.TotalGross, 0),
                    TotalDeductions = ISNULL(agg.TotalDeductions, 0),
                    TotalNet = ISNULL(agg.TotalNet, 0),
                    EmployeeCount = ISNULL(agg.EmployeeCount, 0)
                FROM PayrollRuns pr
                OUTER APPLY (
                    SELECT SUM(GrossSalary) TotalGross,
                           SUM(TotalDeductions) TotalDeductions,
                           SUM(NetPay) TotalNet,
                           COUNT(*) EmployeeCount
                    FROM EmployeePayrollDetails epd
                    WHERE epd.RunId = pr.Id AND epd.IsDeleted = 0
                ) agg
                WHERE pr.IsDeleted = 0;

                CREATE UNIQUE INDEX IX_EmployeePayrollDetails_RunId_EmployeeId
                    ON EmployeePayrollDetails(RunId, EmployeeId)
                    WHERE IsDeleted = 0;

                CREATE UNIQUE INDEX IX_PayrollRuns_Period_PayGroup_Unique
                    ON PayrollRuns(Period, PayGroup)
                    WHERE IsDeleted = 0;
            ");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(@"
                IF EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_PayrollRuns_Period_PayGroup_Unique'
                      AND object_id = OBJECT_ID('PayrollRuns')
                )
                DROP INDEX IX_PayrollRuns_Period_PayGroup_Unique ON PayrollRuns;

                IF EXISTS (
                    SELECT 1 FROM sys.indexes
                    WHERE name = 'IX_EmployeePayrollDetails_RunId_EmployeeId'
                      AND object_id = OBJECT_ID('EmployeePayrollDetails')
                )
                DROP INDEX IX_EmployeePayrollDetails_RunId_EmployeeId ON EmployeePayrollDetails;
            ");
        }
    }
}
