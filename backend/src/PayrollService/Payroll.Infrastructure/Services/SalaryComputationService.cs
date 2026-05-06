using Payroll.Application.Interfaces;
using Payroll.Domain.Entities;
using System.Collections.Generic;

namespace Payroll.Infrastructure.Services;

public class SalaryComputationService : ISalaryComputationService
{
    public decimal CalculateGross(decimal totalCTC, SalaryStructure structure, int lopDays, int workingDays)
    {
        // Monthly CTC
        decimal monthlyCTC = totalCTC / 12;
        
        // Deduction for LOP
        decimal lopDeduction = (monthlyCTC / workingDays) * lopDays;
        
        return monthlyCTC - lopDeduction;
    }

    public decimal CalculatePF(decimal basic)
    {
        // PF is 12% of basic, capped at 1800 (India rules)
        decimal pf = basic * 0.12m;
        return pf > 1800 ? 1800 : pf;
    }

    public decimal CalculateESI(decimal gross)
    {
        // ESI is 0.75% of gross if gross < 21000
        if (gross > 21000) return 0;
        return Math.Round(gross * 0.0075m, 2);
    }

    public decimal CalculateTDS(decimal taxableIncome)
    {
        // Very basic slab-based TDS 
        if (taxableIncome <= 500000) return 0;
        if (taxableIncome <= 1000000) return (taxableIncome - 500000) * 0.10m / 12;
        return (50000 + (taxableIncome - 1000000) * 0.20m) / 12;
    }
}
