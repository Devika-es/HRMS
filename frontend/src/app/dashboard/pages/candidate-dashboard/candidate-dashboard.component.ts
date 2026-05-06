import { Component, OnInit, ChangeDetectorRef, ChangeDetectionStrategy } from '@angular/core';
import { of } from 'rxjs';
import { catchError } from 'rxjs/operators';
import { TokenService } from '../../../core/services/token.service';
import { RecruitmentService } from '../../../recruitment/services/recruitment.service';
import { JobPosting } from '../../../recruitment/models/recruitment.models';

interface CandidateStage {
  icon: string;
  name: string;
  description: string;
  state: 'done' | 'current' | 'locked';
}

interface CandidateApplication {
  candidateId: string;
  offerId?: string;
  jobTitle: string;
  stage: string;
  nextRound: string;
  offerStatus?: string;
  offeredCTC?: number;
  joiningDate?: string;
}

@Component({
  selector: 'app-candidate-dashboard',
  standalone: false,
  templateUrl: './candidate-dashboard.component.html',
  styleUrls: ['./candidate-dashboard.component.css'],
  changeDetection: ChangeDetectionStrategy.Default
})
export class CandidateDashboardComponent implements OnInit {
  userName = '';
  userEmail = '';
  loading = true;
  openJobs: JobPosting[] = [];
  applications: CandidateApplication[] = [];
  offerVisible = false;

  readonly stages: CandidateStage[] = [
    { icon: 'send', name: 'Applied', description: 'Application submitted', state: 'done' },
    { icon: 'manage_search', name: 'Screened', description: 'Profile review', state: 'current' },
    { icon: 'event_available', name: 'Interview', description: 'Next round schedule', state: 'locked' },
    { icon: 'description', name: 'Offer', description: 'Accept or decline', state: 'locked' },
    { icon: 'verified', name: 'Hired', description: 'Employee onboarding', state: 'locked' }
  ];

  constructor(
    private tokenService: TokenService,
    private recruitmentService: RecruitmentService,
    private cdr: ChangeDetectorRef
  ) {}

  ngOnInit(): void {
    const d = this.tokenService.getDecodedToken();
    this.userName = d ? `${d.firstName} ${d.lastName}` : 'User';
    this.userEmail = this.tokenService.getEmail();
    this.loadCandidateWorkspace();
  }

  private loadCandidateWorkspace(): void {
    this.loading = true;
    this.cdr.detectChanges();

    this.recruitmentService.getJobs()
      .pipe(catchError(() => of([])))
      .subscribe((response: any) => {
        const jobs = this.toList(response);
        this.openJobs = jobs.filter((j: any) => (j.status ?? 'Open') === 'Open').slice(0, 4);
        this.cdr.detectChanges();
        this.loadApplications();
      });
  }

  private loadApplications(): void {
    this.recruitmentService.getMyApplications()
      .pipe(catchError(() => of([])))
      .subscribe(result => {
        const candidates = this.toList(result);
        this.applications = candidates
          .map((c: any) => ({
            candidateId: c.candidateId ?? c.id,
            offerId: c.offerId,
            jobTitle: c.jobTitle ?? 'Applied role',
            stage: this.stageLabel(c.stage),
            nextRound: this.nextRoundText(c.stage),
            offerStatus: c.offerStatus ?? this.offerStatus(c.stage),
            offeredCTC: c.offeredCTC,
            joiningDate: c.joiningDate
          }));
        this.offerVisible = this.applications.some(a => !!a.offerStatus || !!a.offerId);
        this.updatePipelineStages(candidates[0]?.stage);
        this.loading = false;
        this.cdr.detectChanges();
      });
  }

  private updatePipelineStages(rawStage: string): void {
    const stageOrder = ['Applied', 'Screened', 'Interview', 'OfferExtended', 'OfferAccepted', 'Hired'];
    const currentIdx = stageOrder.indexOf(rawStage ?? 'Applied');

    const pipelineMap = ['Applied', 'Screened', 'Interview', 'OfferExtended', 'Hired'];
    (this.stages as any[]).forEach((s, i) => {
      const stageIdx = stageOrder.indexOf(pipelineMap[i] ?? s.name);
      if (stageIdx < currentIdx) s.state = 'done';
      else if (stageIdx === currentIdx || (rawStage === 'OfferAccepted' && i === 3)) s.state = 'current';
      else s.state = 'locked';
    });
  }

  respondOffer(application: CandidateApplication, accept: boolean): void {
    if (!application.offerId) return;
    this.recruitmentService.respondToOffer(application.offerId, accept)
      .pipe(catchError(() => of(null)))
      .subscribe((result: any) => {
        this.loadCandidateWorkspace();
      });
  }

  canRespondToOffer(application: CandidateApplication | null): boolean {
    if (!application?.offerId) return false;
    const status = (application.offerStatus ?? '').toLowerCase();
    // API returns "Extended", frontend maps OfferExtended stage to "Offer awaiting your response"
    return status === 'extended' || status === 'offer awaiting your response';
  }

  get primaryApplication(): CandidateApplication | null {
    return this.applications[0] ?? null;
  }

  get greeting(): string {
    const h = new Date().getHours();
    if (h < 12) return 'Good morning';
    if (h < 17) return 'Good afternoon';
    return 'Good evening';
  }

  get applicationSummary(): string {
    if (this.loading) return 'Checking your applications';
    if (this.applications.length === 0) return 'No applications yet';
    return `${this.applications.length} active application${this.applications.length === 1 ? '' : 's'}`;
  }

  private stageLabel(stage: string): string {
    const labels: Record<string, string> = {
      OfferExtended:  'Offer Extended',
      OfferAccepted:  'Offer Accepted',
      OfferDeclined:  'Offer Declined',
      Hired:          '🎉 Hired — Welcome aboard!'
    };
    return labels[stage] ?? stage ?? 'Applied';
  }

  private nextRoundText(stage: string): string {
    if (stage === 'Interview')      return 'Interview round pending schedule';
    if (stage === 'OfferExtended')  return 'Offer letter ready — please accept or decline';
    if (stage === 'OfferAccepted')  return 'Offer accepted — onboarding in progress';
    if (stage === 'Hired')          return 'You are now an employee. Check your employee portal!';
    if (stage === 'Rejected')       return 'Application closed';
    return 'Recruitment team will update your next step';
  }

  private offerStatus(stage: string): string | undefined {
    if (stage === 'OfferExtended') return 'Offer awaiting your response';
    if (stage === 'OfferAccepted') return 'Offer accepted';
    if (stage === 'OfferDeclined') return 'Offer declined';
    if (stage === 'Hired')         return 'Hired';
    return undefined;
  }

  private toList(response: any): any[] {
    if (Array.isArray(response)) return response;
    if (Array.isArray(response?.data?.items)) return response.data.items;
    if (Array.isArray(response?.data)) return response.data;
    if (Array.isArray(response?.items)) return response.items;
    if (Array.isArray(response?.value)) return response.value;
    return [];
  }
}
