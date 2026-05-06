export interface Employee {
  id: string;
  employeeCode: string;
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
  status: string;
  reportingManagerId?: string;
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
  probationEndDate?: string;
  reportingManagerId?: string;
  costCenter?: string;
  address?: string;
  city?: string;
  state?: string;
  pinCode?: string;
  nationality?: string;
  personalEmail?: string;
  governmentId?: string;
  governmentIdType?: string;
}
