export interface JobRequisition {
  id: string;
  requisitionId?: string;  // backend may return either
  title: string;
  departmentId: string;
  reportingManagerId: string;
  ctcRangeLow: number;
  ctcRangeHigh: number;
  headCount: number;
  status: 'Pending' | 'Approved' | 'Rejected' | 'Closed';
  description?: string;
  requiredSkills?: string;
  createdAt: string;
}

export interface CreateRequisitionRequest {
  title: string;
  departmentId: string;
  reportingManagerId: string;
  ctcRangeLow: number;
  ctcRangeHigh: number;
  headCount: number;
  description?: string;
  requiredSkills?: string;
}

export interface JobPosting {
  id: string;
  jobId?: string;
  requisitionId: string;
  title: string;
  description: string;
  status: string;
  applicationDeadline?: string;
  closingDate?: string;
  totalApplicants?: number;
  requirements?: string;
  createdAt: string;
}

export interface Candidate {
  id: string;
  jobId: string;
  fullName: string;
  email: string;
  mobile: string;
  sourceChannel?: string;
  stage: string;  // string from API: "Applied", "Screened", "Interview" etc.
  cvUrl?: string;
  offerId?: string;
  offerStatus?: string;
  createdAt: string;
}

export interface SubmitApplicationRequest {
  jobId: string;
  fullName: string;
  email: string;
  mobile: string;
  sourceChannel?: string;
  cvUrl?: string;
}

export interface Interview {
  id: string;
  candidateId: string;
  scheduledAt: string;
  interviewerIds: string[];
  round: number;
  notes?: string;
}

export interface Offer {
  id: string;
  candidateId: string;
  offeredCTC: number;
  joiningDate: string;
  status: 'Draft' | 'Approved' | 'Sent' | 'Accepted' | 'Declined';
}
