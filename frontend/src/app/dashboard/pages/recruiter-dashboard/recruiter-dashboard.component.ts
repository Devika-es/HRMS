import { Component, OnInit } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { forkJoin, of } from 'rxjs';
import { catchError, timeout } from 'rxjs/operators';
import { TokenService } from '../../../core/services/token.service';
import { RecruitmentService } from '../../../recruitment/services/recruitment.service';
import { environment } from '../../../../environments/environment';

export interface JobItem {
  id: string;
  title: string;
  status: string;
  totalApplicants: number;
  closingDate?: string;
  department?: string;
}

export interface PipelineStage {
  label: string;
  count: number;
  color: string;
}

@Component({
  selector: 'app-recruiter-dashboard',
  standalone: false,
  templateUrl: './recruiter-dashboard.component.html',
  styleUrls: ['./recruiter-dashboard.component.css']
})
export class RecruiterDashboardComponent implements OnInit {
  userName = '';
  loading = true;
  openPositions = 0;
  totalApplications = 0;
  totalJobs = 0;
  pendingRequisitions = 0;
  jobs: JobItem[] = [];

  pipeline: PipelineStage[] = [
    { label: 'Applied', count: 0, color: '#022c5cff' },
    { label: 'Screened', count: 0, color: '#3c065dff' },
    { label: 'Interview', count: 0, color: '#562104ff' },
    { label: 'Offer', count: 0, color: '#2e7d32' },
    { label: 'Hired', count: 0, color: '#f57f17' }
  ];

  constructor(
    private tokenService: TokenService,
    private recruitmentService: RecruitmentService,
    private http: HttpClient
  ) {}

  ngOnInit(): void {
    const d = this.tokenService.getDecodedToken();
    this.userName = d ? `${d.firstName} ${d.lastName}` : 'User';
    this.loadJobs();
  }

  private loadJobs(): void {
    this.loading = true;
    
    // Load Requisitions independently
    this.recruitmentService.getRequisitions().subscribe({
      next: (requisitions) => {
        const allRequisitions = this.toList(requisitions);
        this.pendingRequisitions = allRequisitions.filter((r: any) => this.isStatus(r.status, 'Pending')).length;
      },
      error: (err) => console.error('Failed to load requisitions', err)
    });

    // Load Jobs
    this.recruitmentService.getJobs().subscribe({
      next: (jobs) => {
        const allJobs = this.toList(jobs);
        this.totalJobs = allJobs.length;
        this.openPositions = allJobs.filter((j: any) => this.isOpenJob(j)).length;
        this.totalApplications = allJobs.reduce((sum: number, j: any) => sum + (j.totalApplicants ?? 0), 0);
        this.jobs = allJobs
          .filter((j: any) => this.isOpenJob(j))
          .map((j: any) => ({
            id: j.jobId ?? j.id,
            title: j.title ?? j.jobTitle ?? 'Untitled',
            status: j.status ?? 'Open',
            totalApplicants: j.totalApplicants ?? 0,
            closingDate: j.closingDate ?? j.deadline,
            department: j.department
          }));

        this.loadPipeline(allJobs);
      },
      error: (err) => {
        console.error('Failed to load jobs', err);
        this.loading = false;
      }
    });
  }

  private loadPipeline(allJobs: any[]): void {
    const jobIds = allJobs.map((j: any) => j.jobId ?? j.id).filter(Boolean);
    if (jobIds.length === 0) {
      this.resetPipeline();
      this.loading = false;
      return;
    }

    const pipelineRequests = jobIds.map((jobId: string) =>
      this.recruitmentService.getCandidatePipeline(jobId).pipe(
        catchError(() => of([]))
      )
    );

    forkJoin(pipelineRequests).subscribe({
      next: (results) => {
        const candidates = results.flatMap(result => this.toList(result));
        this.totalApplications = candidates.length || this.totalApplications;
        this.setPipelineCounts(candidates);
        this.loading = false;
      },
      error: (err) => {
        console.error('Failed to load pipeline', err);
        this.resetPipeline();
        this.loading = false;
      }
    });
  }

  private setPipelineCounts(candidates: any[]): void {
    const counts: Record<string, number> = {
      Applied: 0,
      Screened: 0,
      Interview: 0,
      OfferExtended: 0,
      OfferAccepted: 0,
      OfferDeclined: 0,
      Hired: 0,
      Rejected: 0
    };

    for (const candidate of candidates) {
      const stage = candidate.stage;
      if (counts[stage] !== undefined) {
        counts[stage]++;
      }
    }

    this.pipeline = [
      { label: 'Applied', count: counts['Applied'], color: '#022c5cff' },
      { label: 'Screened', count: counts['Screened'], color: '#3c065dff' },
      { label: 'Interview', count: counts['Interview'], color: '#562104ff' },
      { label: 'Offer Ext.', count: counts['OfferExtended'], color: '#2e7d32' },
      { label: 'Offer Acc.', count: counts['OfferAccepted'], color: '#43a047' },
      { label: 'Hired', count: counts['Hired'], color: '#f57f17' },
      { label: 'Rejected', count: counts['Rejected'], color: '#d32f2f' }
    ];
  }

  private resetPipeline(): void {
    this.pipeline = this.pipeline.map(stage => ({ ...stage, count: 0 }));
  }

  private isOpenJob(job: any): boolean {
    return this.isStatus(job.status, 'Open') || !job.status;
  }

  private isStatus(status: unknown, expected: string): boolean {
    return String(status ?? '').trim().toLowerCase() === expected.toLowerCase();
  }

  private toList(response: any): any[] {
    if (Array.isArray(response)) return response;
    if (Array.isArray(response?.data?.items)) return response.data.items;
    if (Array.isArray(response?.data)) return response.data;
    if (Array.isArray(response?.value?.items)) return response.value.items;
    if (Array.isArray(response?.value)) return response.value;
    if (Array.isArray(response?.items)) return response.items;
    return [];
  }

  get greeting(): string {
    const h = new Date().getHours();
    if (h < 12) return 'Good morning';
    if (h < 17) return 'Good afternoon';
    return 'Good evening';
  }

  get maxPipelineCount(): number {
    return Math.max(...this.pipeline.map(p => p.count), 1);
  }

  formatDate(dateStr?: string): string {
    if (!dateStr) return 'N/A';
    try {
      return new Date(dateStr).toLocaleDateString('en-IN', { day: 'numeric', month: 'short', year: 'numeric' });
    } catch {
      return dateStr;
    }
  }
}
