import { Component, OnInit, signal } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { finalize } from 'rxjs/operators';
import { RecruitmentService } from '../../services/recruitment.service';
import { TokenService } from '../../../core/services/token.service';

@Component({
  selector: 'app-job-postings',
  standalone: false,
  templateUrl: './job-postings.component.html',
  styleUrls: ['./job-postings.component.css']
})
export class JobPostingsComponent implements OnInit {
  jobs     = signal<any[]>([]);
  loading  = signal(true);
  errorMsg = signal('');
  showForm = false;
  expandedJobId = '';
  form: FormGroup;

  // Safety timeout — if loading is still true after 10s, force-stop it
  private loadTimeout: ReturnType<typeof setTimeout> | null = null;

  constructor(
    private fb: FormBuilder,
    private service: RecruitmentService,
    private tokenService: TokenService,
    private snackBar: MatSnackBar
  ) {
    this.form = this.fb.group({
      title:               ['', Validators.required],
      department:          ['', Validators.required],
      description:         ['', Validators.required],
      requirements:        ['', Validators.required],
      preferredSkills:     [''],
      applicationDeadline: ['']
    });
  }

  ngOnInit(): void {
    this.load();
  }

  get canPostJob(): boolean {
    return this.tokenService.getRoles().some(r =>
      ['RecruitmentManager', 'Manager', 'SystemAdmin'].includes(r)
    );
  }

  get canApply(): boolean { return !this.canPostJob; }

  load(): void {
    this.loading.set(true);
    this.errorMsg.set('');

    // Safety net: force-stop spinner after 10 seconds no matter what
    if (this.loadTimeout) clearTimeout(this.loadTimeout);
    this.loadTimeout = setTimeout(() => {
      if (this.loading()) {
        this.loading.set(false);
        this.errorMsg.set('Unable to load job postings. Please try again.');
      }
    }, 10000);

    this.service.getJobs().pipe(
      // finalize ALWAYS runs — success, error, or complete with empty result
      finalize(() => {
        this.loading.set(false);
        if (this.loadTimeout) { clearTimeout(this.loadTimeout); this.loadTimeout = null; }
      })
    ).subscribe({
      next: (r: any) => {
        const list: any[] = Array.isArray(r) ? r : this.service.toList(r);
        this.jobs.set(list.filter(job => this.isVisibleJob(job)));
      },
      error: (err: any) => {
        console.error('Failed to load jobs:', err);
        this.errorMsg.set('Unable to load job postings. Please try again.');
      }
    });
  }

  createJob(): void {
    if (this.form.invalid) return;
    const v = this.form.value;
    const payload = {
      title:           v.title,
      department:      v.department,
      description:     v.description,
      requirements:    v.requirements,
      preferredSkills: v.preferredSkills || null,
      closingDate:     v.applicationDeadline || null,
      requisitionId:   null
    };
    this.service.createJob(payload).subscribe({
      next: () => {
        this.snackBar.open('Job posted successfully', 'Close', { duration: 3000 });
        this.showForm = false;
        this.form.reset();
        this.load();
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Failed to post job', 'Close', { duration: 3000 })
    });
  }

  apply(job: any): void {
    const d = this.tokenService.getDecodedToken();
    const email = this.tokenService.getEmail();
    const jobId = job.jobId ?? job.id;
    if (!d || !email || !jobId) return;

    this.service.applyForJob({
      jobId,
      fullName: `${d.firstName} ${d.lastName}`.trim(),
      email,
      mobile: (d as any).phoneNumber ?? '',
      sourceChannel: 'Candidate Portal'
    }).subscribe({
      next: (r: any) => {
        this.snackBar.open(
          r?.alreadyApplied ? 'You have already applied for this job.' : 'Application submitted successfully!',
          'Close', { duration: 3000 }
        );
      },
      error: err => this.snackBar.open(err.error?.message ?? 'Could not submit application', 'Close', { duration: 3000 })
    });
  }

  toggleDetails(job: any): void {
    const id = job.jobId ?? job.id;
    this.expandedJobId = this.expandedJobId === id ? '' : id;
  }

  isExpanded(job: any): boolean {
    return this.expandedJobId === (job.jobId ?? job.id);
  }

  jobSummary(job: any): string {
    return job.summary ?? job.description ?? job.requirements ?? 'Open role at PeopleCore';
  }

  jobLocation(job: any): string {
    return job.location ?? job.branch ?? job.workMode ?? 'Location to be shared';
  }

  jobDepartment(job: any): string {
    return job.department ?? job.departmentName ?? 'Hiring team';
  }

  jobExperience(job: any): string {
    return job.experience ?? job.experienceRange ?? 'Experience as per role';
  }

  jobSkills(job: any): string[] {
    const raw = job.requiredSkills ?? job.requirements ?? '';
    if (Array.isArray(raw)) return raw;
    return String(raw).split(/[,;|]/).map((s: string) => s.trim()).filter(Boolean).slice(0, 6);
  }

  getStatusClass(status: string): string {
    return status === 'Open' ? 'status-approved' : 'status-rejected';
  }

  private isVisibleJob(job: any): boolean {
    const status = String(job?.status ?? 'Open').toLowerCase();
    return status === 'open' || this.canPostJob;
  }
}
