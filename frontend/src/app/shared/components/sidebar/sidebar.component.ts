import { Component, Input, OnInit } from '@angular/core';
import { TokenService } from '../../../core/services/token.service';
import { LeaveService } from '../../../leave/services/leave.service';
import { CurrentEmployeeService } from '../../../core/services/current-employee.service';
import { Roles } from '../../../core/constants/roles.constants';

type MenuKey =
  | 'dashboard'
  | 'my-profile'
  | 'employees'
  | 'leave'
  | 'attendance'
  | 'payroll-run'
  | 'salary-setup'
  | 'requisitions'
  | 'pipeline'
  | 'open-jobs';

interface NavItem {
  key: MenuKey;
  label: string;
  icon: string;
  route: string;
  section?: string;
}

const roleMenuMap: Record<string, MenuKey[]> = {
  [Roles.SystemAdmin]: [
    'dashboard', 'employees', 'leave', 'attendance',
    'payroll-run', 'salary-setup', 'requisitions',
    'pipeline', 'open-jobs'
  ],
  [Roles.Manager]: [
    'dashboard', 'employees', 'leave', 'attendance',
    'payroll-run'
  ],
  [Roles.PayrollAdmin]: [
    'dashboard', 'payroll-run', 'salary-setup'
  ],
  [Roles.RecruitmentManager]: [
    'dashboard', 'requisitions', 'pipeline', 'open-jobs'
  ],
  [Roles.Employee]: [
    'dashboard', 'my-profile', 'leave', 'attendance'
  ],
  [Roles.Candidate]: [
    'dashboard', 'open-jobs'
  ]
};

@Component({
  selector: 'app-sidebar',
  standalone: false,
  template: `
    <div class="sidebar-inner">

      <!-- Brand -->
      <div class="sidebar-brand">
        <div class="brand-icon">
          <span class="material-icons">corporate_fare</span>
        </div>
        <span class="brand-name" *ngIf="opened">PeopleCore</span>
      </div>

      <!-- Nav -->
      <nav class="sidebar-nav">
        <ng-container *ngFor="let section of sections">
          <div class="nav-section-label" *ngIf="opened && getSectionItems(section).length > 0">
            {{ section }}
          </div>
          <a
            *ngFor="let item of getSectionItems(section)"
            [routerLink]="item.key === 'dashboard' ? dashboardRoute : item.route"
            routerLinkActive="active"
            class="nav-item"
            [title]="!opened ? item.label : ''"
          >
            <span class="nav-icon material-icons">{{ item.icon }}</span>
            <span class="nav-label" *ngIf="opened">{{ item.label }}</span>
            <span class="nav-badge" *ngIf="item.route === '/leave' && canApproveLeaves && leaveService.pendingCount() > 0">
              {{ leaveService.pendingCount() }}
            </span>
          </a>
        </ng-container>
      </nav>

      <!-- Footer -->
      <div class="sidebar-footer" *ngIf="opened">
        <div class="footer-role">{{ primaryRole }}</div>
        <div class="footer-hint">HRMS v1.0</div>
      </div>

    </div>
  `,
  styles: [`
    :host {
      display: flex;
      flex-direction: column;
      height: 100%;
    }

    .sidebar-inner {
      display: flex;
      flex-direction: column;
      height: 100%;
      background: #0f172a;
      overflow: hidden;
    }

    /* ── Brand ─────────────────────────────────────────────── */
    .sidebar-brand {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 20px 16px 16px;
      border-bottom: 1px solid rgba(255,255,255,0.07);
      flex-shrink: 0;
    }
    .brand-icon {
      width: 34px;
      height: 34px;
      border-radius: 10px;
      background: linear-gradient(135deg, #3b82f6, #6366f1);
      display: flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
    }
    .brand-icon .material-icons {
      font-size: 18px;
      color: #fff;
    }
    .brand-name {
      font-size: 15px;
      font-weight: 800;
      color: #f1f5f9;
      letter-spacing: -0.3px;
      font-family: 'Plus Jakarta Sans', sans-serif;
      white-space: nowrap;
    }

    /* ── Nav ───────────────────────────────────────────────── */
    .sidebar-nav {
      flex: 1;
      overflow-y: auto;
      overflow-x: hidden;
      padding: 12px 8px;
      scrollbar-width: none;
    }
    .sidebar-nav::-webkit-scrollbar { display: none; }

    .nav-section-label {
      font-size: 10px;
      font-weight: 700;
      text-transform: uppercase;
      letter-spacing: 1.4px;
      color: #475569;
      padding: 12px 10px 6px;
      font-family: 'Plus Jakarta Sans', sans-serif;
    }

    .nav-item {
      display: flex;
      align-items: center;
      gap: 10px;
      padding: 9px 12px;
      border-radius: 10px;
      margin-bottom: 2px;
      text-decoration: none;
      cursor: pointer;
      transition: background 0.15s ease, color 0.15s ease;
      position: relative;
      min-height: 40px;
    }
    .nav-item:hover {
      background: rgba(255,255,255,0.06);
    }
    .nav-item.active {
      background: rgba(59,130,246,0.18);
    }
    .nav-item.active::before {
      content: '';
      position: absolute;
      left: 0;
      top: 50%;
      transform: translateY(-50%);
      width: 3px;
      height: 20px;
      background: #3b82f6;
      border-radius: 0 3px 3px 0;
    }

    .nav-icon {
      font-size: 19px;
      color: #64748b;
      flex-shrink: 0;
      transition: color 0.15s ease;
    }
    .nav-item:hover .nav-icon {
      color: #94a3b8;
    }
    .nav-item.active .nav-icon {
      color: #60a5fa;
    }

    .nav-label {
      font-size: 13.5px;
      font-weight: 600;
      color: #94a3b8;
      font-family: 'Plus Jakarta Sans', sans-serif;
      letter-spacing: 0.1px;
      white-space: nowrap;
      transition: color 0.15s ease;
    }
    .nav-item:hover .nav-label {
      color: #cbd5e1;
    }
    .nav-item.active .nav-label {
      color: #e2e8f0;
      font-weight: 700;
    }

    .nav-badge {
      margin-left: auto;
      min-width: 18px;
      height: 18px;
      padding: 0 5px;
      border-radius: 999px;
      background: #ef4444;
      color: #fff;
      font-size: 10px;
      font-weight: 800;
      display: inline-flex;
      align-items: center;
      justify-content: center;
      flex-shrink: 0;
    }

    /* ── Footer ────────────────────────────────────────────── */
    .sidebar-footer {
      padding: 12px 16px;
      border-top: 1px solid rgba(255,255,255,0.07);
      flex-shrink: 0;
    }
    .footer-role {
      font-size: 11px;
      font-weight: 700;
      color: #3b82f6;
      text-transform: uppercase;
      letter-spacing: 0.8px;
      font-family: 'Plus Jakarta Sans', sans-serif;
    }
    .footer-hint {
      font-size: 10px;
      color: #334155;
      margin-top: 2px;
      font-family: 'Plus Jakarta Sans', sans-serif;
    }
  `]
})
export class SidebarComponent implements OnInit {
  @Input() opened = true;
  canApproveLeaves = false;
  primaryRole = '';

  readonly sections = ['Overview', 'People', 'Finance', 'Recruitment'];

  navItems: NavItem[] = [
    { key: 'dashboard',    label: 'Dashboard',    icon: 'dashboard',       route: '/dashboard',                    section: 'Overview'     },
    { key: 'my-profile',   label: 'My Profile',   icon: 'account_circle',  route: '/dashboard/employee/profile',   section: 'Overview'     },
    { key: 'employees',    label: 'Employees',    icon: 'people',          route: '/employees',                    section: 'People'       },
    { key: 'leave',        label: 'Leave',        icon: 'event_busy',      route: '/leave',                        section: 'People'       },
    { key: 'attendance',   label: 'Attendance',   icon: 'access_time',     route: '/attendance',                   section: 'People'       },
    { key: 'payroll-run',  label: 'Payroll Run',  icon: 'payments',        route: '/payroll/run',                  section: 'Finance'      },
    { key: 'salary-setup', label: 'Salary Setup', icon: 'account_balance', route: '/payroll/salary',               section: 'Finance'      },
    { key: 'requisitions', label: 'Requisitions', icon: 'assignment',      route: '/recruitment/requisitions',     section: 'Recruitment'  },
    { key: 'pipeline',     label: 'Pipeline',     icon: 'view_kanban',     route: '/recruitment/pipeline',         section: 'Recruitment'  },
    { key: 'open-jobs',    label: 'Open Jobs',    icon: 'work_outline',    route: '/recruitment/jobs',             section: 'Recruitment'  },
  ];

  constructor(
    private tokenService: TokenService,
    private currentEmployee: CurrentEmployeeService,
    public leaveService: LeaveService
  ) {}

  ngOnInit(): void {
    const roles = this.tokenService.getRoles();
    this.canApproveLeaves = roles.some(r => [Roles.Manager, Roles.SystemAdmin].includes(r as any));
    this.primaryRole = this.tokenService.getPrimaryRole();
    this.currentEmployee.load();
  }

  get dashboardRoute(): string {
    return this.tokenService.getDashboardRoute();
  }

  get visibleItems(): NavItem[] {
    const allowed = new Set<MenuKey>();
    for (const role of this.tokenService.getRoles()) {
      for (const key of roleMenuMap[role] ?? []) allowed.add(key);
    }
    return this.navItems.filter(item => allowed.has(item.key));
  }

  getSectionItems(section: string): NavItem[] {
    return this.visibleItems.filter(item => item.section === section);
  }
}
