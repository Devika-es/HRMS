import { Component, OnInit, ViewChild, AfterViewInit, signal, computed } from '@angular/core';
import { MatTableDataSource } from '@angular/material/table';
import { MatPaginator, PageEvent } from '@angular/material/paginator';
import { MatSort, Sort } from '@angular/material/sort';
import { MatSnackBar } from '@angular/material/snack-bar';
import { MatDialog } from '@angular/material/dialog';
import { Router } from '@angular/router';
import { EmployeeService } from '../../services/employee.service';
import { TokenService } from '../../../core/services/token.service';
import { Employee } from '../../models/employee.model';
import { ConfirmDialogComponent } from '../../../shared/components/confirm-dialog/confirm-dialog.component';

@Component({
  selector: 'app-employee-list',
  standalone: false,
  templateUrl: './employee-list.component.html',
  styleUrls: ['./employee-list.component.css']
})
export class EmployeeListComponent implements OnInit, AfterViewInit {

  displayedColumns = [
    'employee',
    'role',
    'employment',
    'status',
    'actions'
  ];

  // Signals for reactive state
  employees   = signal<Employee[]>([]);
  loading     = signal(false);
  totalCount  = signal(0);
  currentPage = signal(1);
  pageSize    = signal(20);
  searchValue = signal('');
  filterDept  = signal('');
  filterType  = signal('');
  sortField   = signal('');
  sortDir     = signal<'asc' | 'desc'>('asc');
  syncLoading = signal(false);
  syncResult  = signal<string | null>(null);

  // Derived: is the current user an HR/admin role?
  readonly isHR = computed(() => {
    const roles = this.tokenService.getRoles();
    return roles.some(r => ['Manager', 'SystemAdmin'].includes(r));
  });

  readonly isSystemAdmin = computed(() => {
    const roles = this.tokenService.getRoles();
    return roles.includes('SystemAdmin');
  });

  dataSource = new MatTableDataSource<Employee>();

  departments = ['Engineering', 'HR', 'Finance', 'Sales', 'Marketing', 'Operations', 'Legal', 'Product', 'Design', 'Support'];
  employmentTypes = ['Full-time', 'Part-time', 'Contract', 'Intern'];

  @ViewChild(MatPaginator) paginator!: MatPaginator;
  @ViewChild(MatSort) sort!: MatSort;

  constructor(
    private employeeService: EmployeeService,
    private tokenService: TokenService,
    private router: Router,
    private snackBar: MatSnackBar,
    private dialog: MatDialog
  ) {}

  ngOnInit(): void {
    this.loadEmployees();
  }

  ngAfterViewInit(): void {
    // Guard: sort may be undefined if the table is hidden by *ngIf when this runs
    if (!this.sort) return;
    this.sort.sortChange.subscribe((s: Sort) => {
      this.sortField.set(s.active);
      this.sortDir.set((s.direction as 'asc' | 'desc') || 'asc');
      this.currentPage.set(1);
      this.loadEmployees();
    });
  }

  loadEmployees(): void {
    this.loading.set(true);
    this.employeeService.getAll({
      search:         this.searchValue() || undefined,
      department:     this.filterDept() || undefined,
      employmentType: this.filterType() || undefined,
      page:           this.currentPage(),
      pageSize:       this.pageSize()
    }).subscribe({
      next: result => {
        const raw = result.data as any;
        const items: Employee[] = raw?.items ?? (Array.isArray(raw) ? raw : []);
        this.totalCount.set(raw?.totalCount ?? items.length);
        this.employees.set(items);
        this.dataSource.data = items;
        this.loading.set(false);
        // Wire sort after the table renders (it's inside *ngIf="!loading()")
        setTimeout(() => {
          if (this.sort && !this.sort.sortChange.observed) {
            this.sort.sortChange.subscribe((s: Sort) => {
              this.sortField.set(s.active);
              this.sortDir.set((s.direction as 'asc' | 'desc') || 'asc');
              this.currentPage.set(1);
              this.loadEmployees();
            });
          }
        });
      },
      error: () => {
        this.snackBar.open('Failed to load employees', 'Close', { duration: 3000 });
        this.loading.set(false);
      }
    });
  }

  onSearch(value: string): void {
    this.searchValue.set(value);
    this.currentPage.set(1);
    this.loadEmployees();
  }

  onDeptFilter(value: string): void {
    this.filterDept.set(value);
    this.currentPage.set(1);
    this.loadEmployees();
  }

  onTypeFilter(value: string): void {
    this.filterType.set(value);
    this.currentPage.set(1);
    this.loadEmployees();
  }

  onPageChange(event: PageEvent): void {
    this.currentPage.set(event.pageIndex + 1);
    this.pageSize.set(event.pageSize);
    this.loadEmployees();
  }

  clearFilters(): void {
    this.searchValue.set('');
    this.filterDept.set('');
    this.filterType.set('');
    this.currentPage.set(1);
    this.loadEmployees();
  }

  viewEmployee(id: string): void {
    this.router.navigate(['/employees', id]);
  }

  createEmployee(): void {
    this.router.navigate(['/employees/create']);
  }

  syncUsersToEmployees(): void {
    const dialogRef = this.dialog.open(ConfirmDialogComponent, {
      width: '420px',
      data: {
        title: 'Sync users',
        message: "This will create Employee profiles for all users who don't have one. Continue?",
        confirmText: 'Sync',
        cancelText: 'Cancel'
      }
    });

    dialogRef.afterClosed().subscribe(confirmed => {
      if (!confirmed) return;

      this.syncLoading.set(true);
      this.employeeService.syncUsersToEmployees().subscribe({
        next: result => {
          const details = (result.details ?? [])
            .map(d => `${d.email}: ${d.status}${d.employeeCode ? ` (${d.employeeCode})` : ''}`)
            .join('\n');
          const summary = `Synced: ${result.synced}\nSkipped: ${result.skipped}${details ? `\n\n${details}` : ''}`;
          this.syncResult.set(summary);
          this.syncLoading.set(false);
          this.loadEmployees();

          this.dialog.open(ConfirmDialogComponent, {
            width: '520px',
            data: {
              title: 'Sync complete',
              message: summary,
              confirmText: 'OK',
              cancelText: ''
            }
          });
        },
        error: err => {
          this.syncLoading.set(false);
          this.snackBar.open(err.error?.message || 'User sync failed', 'Close', { duration: 4000 });
        }
      });
    });
  }

  getStatusClass(status: string): string {
    const map: Record<string, string> = {
      Active:       'status-active',
      Probation:    'status-probation',
      NoticePeriod: 'status-notice',
      Suspended:    'status-suspended',
      Resigned:     'status-resigned',
      Terminated:   'status-terminated',
      Alumni:       'status-alumni'
    };
    return map[status] ?? 'status-default';
  }

  getEmploymentTypeClass(type: string): string {
    const map: Record<string, string> = {
      'Full-time': 'type-fulltime',
      'Part-time': 'type-parttime',
      'Contract':  'type-contract',
      'Intern':    'type-intern'
    };
    return map[type] ?? 'type-default';
  }

  getInitials(name: string): string {
    return name.split(' ').map(n => n[0]).slice(0, 2).join('').toUpperCase();
  }
}
