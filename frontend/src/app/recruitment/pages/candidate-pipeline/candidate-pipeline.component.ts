import { Component, OnInit, signal, computed } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { RecruitmentService } from '../../services/recruitment.service';
import { Candidate } from '../../models/recruitment.models';

interface StageConfig {
  key: string;
  label: string;
  color: string;
  next?: string;
  /** Numeric order in the pipeline (lower = earlier) */
  order: number;
}

@Component({
  selector: 'app-candidate-pipeline',
  standalone: false,
  templateUrl: './candidate-pipeline.component.html',
  styleUrls: ['./candidate-pipeline.component.css']
})
export class CandidatePipelineComponent implements OnInit {
  jobs: any[] = [];
  selectedJobId = '';
  loading = false;
  showApplyForm = false;
  applyForm: FormGroup;

  // Signal holding all candidates for the selected job
  private candidatesSignal = signal<Candidate[]>([]);

  // Full pipeline with order index for cumulative counting
  stageConfig: StageConfig[] = [
    { key: 'Applied',       label: 'Applied',        color: '#1e1b4b', next: 'Screened',      order: 0 },
    { key: 'Screened',      label: 'Screened',       color: '#4c1d95', next: 'Interview',     order: 1 },
    { key: 'Interview',     label: 'Interview',      color: '#7c2d12', next: 'OfferExtended', order: 2 },
    { key: 'OfferExtended', label: 'Offer Extended', color: '#713f12',                        order: 3 },
    { key: 'OfferDeclined', label: 'Offer Declined', color: '#450a0a',                        order: 4 },
    { key: 'Hired',         label: 'Hired',          color: '#14532d',                        order: 5 },
    { key: 'Rejected',      label: 'Rejected',       color: '#3f0000',                        order: 6 },
  ];

  // Lookup: stage key → numeric order
  private readonly stageOrder: Record<string, number> = Object.fromEntries(
    this.stageConfig.map(s => [s.key, s.order])
  );

  constructor(
    private fb: FormBuilder,
    private service: RecruitmentService,
    private snackBar: MatSnackBar
  ) {
    this.applyForm = this.fb.group({
      jobId:         ['', Validators.required],
      fullName:      ['', Validators.required],
      email:         ['', [Validators.required, Validators.email]],
      mobile:        ['', Validators.required],
      sourceChannel: ['Direct'],
      cvUrl:         ['']
    });
  }

  ngOnInit(): void {
    this.service.getJobs().subscribe({
      next: (r: any) => {
        this.jobs = Array.isArray(r) ? r : (r?.data ?? r?.value ?? []);
      },
      error: () => {}
    });
  }

  loadPipeline(jobId: string): void {
    this.selectedJobId = jobId;
    this.applyForm.patchValue({ jobId });
    this.loading = true;
    // Clear stale data immediately so counts reset
    this.candidatesSignal.set([]);
    this.service.getCandidatePipeline(jobId).subscribe({
      next: (r: any) => {
        const list: Candidate[] = Array.isArray(r) ? r : (r?.data ?? r?.value ?? []);
        this.candidatesSignal.set(this.dedupeCandidates(list));
        this.loading = false;
      },
      error: () => { this.loading = false; }
    });
  }

  /**
   * Kanban column: candidates whose CURRENT stage exactly matches the column.
   */
  getCandidatesByStage(stage: string): Candidate[] {
    return this.candidatesSignal().filter(c => c.stage === stage);
  }

  /**
   * Legend badge: cumulative count of candidates who reached OR passed this stage.
   *
   * For forward-progression stages (Applied → Screened → Interview → OfferExtended → Hired):
   *   count = candidates whose current stage order >= this stage's order
   *
   * For Rejected: count = candidates currently in Rejected (terminal, no order comparison)
   */
  getStageBadgeCount(stageKey: string): number {
    const all = this.candidatesSignal();
    if (stageKey === 'Rejected' || stageKey === 'OfferDeclined') {
      return all.filter(c => c.stage === stageKey).length;
    }
    const targetOrder = this.stageOrder[stageKey] ?? 0;
    return all.filter(c => {
      // Rejected candidates did not "pass through" the forward stages
      if (c.stage === 'Rejected') return false;
      const candidateOrder = this.stageOrder[c.stage] ?? -1;
      return candidateOrder >= targetOrder;
    }).length;
  }

  moveStage(candidateId: string, stage: string): void {
    if (stage === 'Hired') {
      this.snackBar.open('Send an offer first. Candidate becomes hired only after accepting it.', 'Close', { duration: 3500 });
      return;
    }
    this.service.updateCandidateStage(candidateId, stage).subscribe({
      next: () => {
        this.snackBar.open(`Moved to ${stage.replace(/([A-Z])/g, ' $1').trim()}`, 'Close', { duration: 2000 });
        this.loadPipeline(this.selectedJobId);
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed to update stage', 'Close', { duration: 3000 })
    });
  }

  sendOffer(candidate: Candidate): void {
    const ctc = window.prompt(`Offered CTC for ${candidate.fullName}`, '600000');
    if (!ctc) return;
    const joiningDate = window.prompt('Joining date (YYYY-MM-DD)', this.defaultJoiningDate());
    if (!joiningDate) return;

    this.service.createOffer({
      jobId: candidate.jobId,
      candidateId: candidate.id,
      offeredCTC: Number(ctc),
      joiningDate,
      validityDays: 7
    }).subscribe({
      next: () => {
        this.snackBar.open('Offer letter sent to candidate', 'Close', { duration: 3000 });
        this.loadPipeline(this.selectedJobId);
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Could not send offer', 'Close', { duration: 3000 })
    });
  }

  submitApplication(): void {
    if (this.applyForm.invalid) return;
    this.service.applyForJob(this.applyForm.value).subscribe({
      next: r => {
        this.snackBar.open((r as any)?.alreadyApplied ? `${r.fullName} already applied for this job` : `Application submitted for ${r.fullName}`, 'Close', { duration: 3000 });
        this.showApplyForm = false;
        this.applyForm.reset({ jobId: this.selectedJobId, sourceChannel: 'Direct' });
        this.loadPipeline(this.selectedJobId);
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed', 'Close', { duration: 3000 })
    });
  }

  private dedupeCandidates(list: Candidate[]): Candidate[] {
    const priority: Record<string, number> = {
      Hired: 8,
      OfferAccepted: 7,
      OfferExtended: 6,
      Interview: 5,
      Screened: 4,
      Applied: 3,
      OfferDeclined: 2,
      Rejected: 1
    };
    return Array.from(
      list.reduce((map, candidate) => {
        const key = (candidate.email ?? '').trim().toLowerCase();
        const existing = map.get(key);
        if (!existing || (priority[candidate.stage] ?? 0) > (priority[existing.stage] ?? 0)) {
          map.set(key, candidate);
        }
        return map;
      }, new Map<string, Candidate>()).values()
    );
  }

  private defaultJoiningDate(): string {
    const date = new Date();
    date.setDate(date.getDate() + 14);
    return date.toISOString().slice(0, 10);
  }
}
