export const Roles = {
  SystemAdmin: 'SystemAdmin',
  Manager: 'Manager',
  PayrollAdmin: 'PayrollAdmin',
  Employee: 'Employee',
  RecruitmentManager: 'RecruitmentManager',
  Candidate: 'Candidate'
} as const;

export type Role = typeof Roles[keyof typeof Roles];
