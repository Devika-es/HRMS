export interface PayrollRun {
  runId: string;
  period: string;
  payGroup: string;
  status: string;
  totalGross: number;
  totalDeductions: number;
  totalNet: number;
  employeeCount: number;
  createdAt: string;
  details: EmployeePayrollDetail[];
}

export interface EmployeePayrollDetail {
  employeeId: string;
  grossSalary: number;
  totalDeductions: number;
  netPay: number;
  lopDays: number;
  pfEmployee: number;
  pfEmployer: number;
  esiEmployee: number;
  esiEmployer: number;
  tds: number;
  payslipUrl?: string;
}

export interface InitiatePayrollRequest {
  period: string;
  payGroup?: string;
}

export interface SalaryStructure {
  id: string;
  name: string;
  description: string;
  gradeId: string;
  effectiveFrom: string;
  isActive: boolean;
}
