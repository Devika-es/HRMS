import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { environment } from '../../../environments/environment';
import {
  JobRequisition, CreateRequisitionRequest,
  JobPosting, Candidate, SubmitApplicationRequest, Offer
} from '../models/recruitment.models';

@Injectable({ providedIn: 'root' })
export class RecruitmentService {
  private base = `${environment.apiUrl}/api/v1/recruitment`;

  constructor(private http: HttpClient) {}

  // Requisitions
  getRequisitions(): Observable<JobRequisition[]> {
    return this.http.get<JobRequisition[]>(`${this.base}/requisitions`);
  }
  createRequisition(body: CreateRequisitionRequest): Observable<{ requisitionId: string; title: string; status: string }> {
    return this.http.post<{ requisitionId: string; title: string; status: string }>(`${this.base}/requisitions`, body);
  }
  approveRequisition(id: string, approve: boolean, reason?: string): Observable<unknown> {
    return this.http.patch(`${this.base}/requisitions/${id}/approve`, { approve, reason });
  }

  // Jobs
  getJobs(): Observable<JobPosting[]> {
    return this.http.get<any>(`${this.base}/jobs`).pipe(
      map(response => this.toList(response))
    );
  }
  createJob(body: {
    title: string;
    department: string;
    description: string;
    requirements: string;
    preferredSkills?: string;
    closingDate?: string;
    requisitionId?: string | null;
  }): Observable<unknown> {
    // Map frontend form fields to backend command fields
    const payload = {
      title:           body.title,
      department:      body.department,
      description:     body.description,
      requirements:    body.requirements,
      preferredSkills: body.preferredSkills || null,
      closingDate:     body.closingDate || null,
      requisitionId:   body.requisitionId || null
    };
    return this.http.post(`${this.base}/jobs`, payload);
  }
  getCandidatePipeline(jobId: string): Observable<Candidate[]> {
    return this.http.get<Candidate[]>(`${this.base}/jobs/${jobId}/pipeline`);
  }

  // Candidates
  applyForJob(body: SubmitApplicationRequest): Observable<{ candidateId: string; fullName: string; stage: string }> {
    return this.http.post<{ candidateId: string; fullName: string; stage: string }>(`${this.base}/candidates/apply`, body);
  }
  updateCandidateStage(id: string, stage: string): Observable<unknown> {
    const stageMap: Record<string, number> = {
      'Applied': 0, 'Screened': 1, 'Interview': 2,
      'OfferExtended': 3, 'OfferAccepted': 4, 'OfferDeclined': 5,
      'Hired': 6, 'Rejected': 7
    };
    return this.http.patch(`${this.base}/candidates/${id}/stage`, {
      candidateId: id,
      newStage: stageMap[stage] ?? 0
    });
  }
  getMyApplications(): Observable<any[]> {
    return this.http.get<any[]>(`${this.base}/candidates/me`);
  }

  // Interviews
  scheduleInterview(body: { candidateId: string; scheduledAt: string; interviewerIds: string[]; round: number }): Observable<unknown> {
    return this.http.post(`${this.base}/interviews`, body);
  }
  submitScorecard(interviewId: string, body: { interviewId: string; recommendation: string; notes: string }): Observable<unknown> {
    return this.http.post(`${this.base}/interviews/${interviewId}/scorecard`, body);
  }

  // Offers
  createOffer(body: { jobId: string; candidateId: string; offeredCTC: number; joiningDate: string; validityDays?: number }): Observable<any> {
    return this.http.post(`${this.base}/offers`, body);
  }
  approveOffer(id: string): Observable<unknown> {
    return this.http.patch(`${this.base}/offers/${id}/approve`, {});
  }
  respondToOffer(id: string, accept: boolean): Observable<unknown> {
    return this.http.patch(`${this.base}/offers/${id}/respond`, { accept });
  }

  toList(response: any): any[] {
    if (Array.isArray(response)) return response;
    if (Array.isArray(response?.data?.items)) return response.data.items;
    if (Array.isArray(response?.data)) return response.data;
    if (Array.isArray(response?.value?.items)) return response.value.items;
    if (Array.isArray(response?.value)) return response.value;
    if (Array.isArray(response?.items)) return response.items;
    if (Array.isArray(response?.result)) return response.result;
    return [];
  }
}
