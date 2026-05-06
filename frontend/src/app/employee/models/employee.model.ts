export interface Employee {
  id: string;
  employeeCode: string;
  firstName: string;
  lastName: string;
  fullName?: string;
  dateOfBirth?: string;
  gender: string;
  nationality?: string;
  governmentId?: string;
  governmentIdType?: string;
  phone: string;
  email: string;
  personalEmail?: string;
  address?: string;
  city?: string;
  state?: string;
  pinCode?: string;
  department: string;
  designation: string;
  branch: string;
  costCenter?: string;
  employmentType: string;
  joiningDate: string;
  probationEndDate?: string;
  confirmationDate?: string;
  lastWorkingDate?: string;
  status: string;
  reportingManagerId?: string;
  reportingManagerName?: string;
  reportingManagerCode?: string;
  isOrgRoot?: boolean;
  profilePictureUrl?: string;
  isOnboardingComplete?: boolean;
  isOffboardingComplete?: boolean;
  terminationReason?: string;
  createdAt?: string;
  emergencyContacts?: EmergencyContact[];
  employmentHistories?: EmploymentHistory[];
  documents?: EmployeeDocument[];
  salary?: EmployeeSalarySummary | null;
}

export interface CreateEmployeeRequest {
  firstName: string;
  lastName: string;
  email: string;
  phone: string;
  department: string;
  designation: string;
  branch: string;
  employmentType: string;
  gender: string;
  joiningDate: string;
  dateOfBirth?: string;
  nationality?: string;
}

export interface EmergencyContact {
  id?: string;
  fullName: string;
  relationship: string;
  phone: string;
  email?: string;
  isPrimary?: boolean;
}

export interface EmploymentHistory {
  id: string;
  department: string;
  designation: string;
  branch: string;
  employmentType: string;
  effectiveFrom: string;
  effectiveTo?: string;
  remarks?: string;
}

export interface EmployeeDocument {
  id: string;
  documentType: string;
  fileName: string;
  blobUrl: string;
  version: number;
  fileSizeBytes: number;
  description?: string;
  uploadedAt: string;
  uploadedBy?: string;
}

export interface EmployeeSalarySummary {
  employeeId: string;
  currentCtc: number;
  salaryStructureId: string;
  salaryStructureName: string;
  effectiveFrom: string;
}
