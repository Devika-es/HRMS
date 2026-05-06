using Payroll.Domain.Entities;
using System.Collections.Generic;

namespace Payroll.Application.Interfaces;

public interface ISalaryComputationService
{
    decimal CalculateGross(decimal totalCTC, SalaryStructure structure, int lopDays, int workingDays);
    decimal CalculatePF(decimal basic);
    decimal CalculateESI(decimal gross);
    decimal CalculateTDS(decimal taxableIncome);
}
 public class SalaryComputationResult
{
    public decimal GrossSalary { get; set; }
    public decimal TotalDeductions { get; set; }
    public decimal NetPay { get; set; }
    public decimal PFEmployee { get; set; }
    public decimal PFEmployer { get; set; }
    public decimal ESIEmployee { get; set; }
    public decimal ESIEmployer { get; set; }
    public decimal TDS { get; set; }
    public List<PayrollLineItem> LineItems { get; set; } = new();
}
