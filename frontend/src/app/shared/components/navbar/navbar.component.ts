import { Component, Output, EventEmitter, OnInit } from '@angular/core';
import { Router } from '@angular/router';
import { Store } from '@ngrx/store';
import { TokenService } from '../../../core/services/token.service';
import { CurrentEmployeeService } from '../../../core/services/current-employee.service';
import { logout } from '../../../auth/store/auth.actions';

@Component({
  selector: 'app-navbar',
  standalone: false,
  template: `
    <div class="navbar" [style.background]="navGradient">
      <button class="menu-btn" (click)="toggleSidebar.emit()">
        <span class="material-icons">menu</span>
      </button>
      <div class="brand">
        <span class="material-icons brand-icon">hub</span>
        <span class="brand-text">PeopleCore</span>
        <span class="brand-sub">HRMS</span>
      </div>
      <span class="spacer"></span>
      <div class="user-meta">
        <span class="user-name">{{ userName }}</span>
        <span class="user-role">{{ userRoleLabel }}</span>
      </div>
      <button class="avatar-btn" [matMenuTriggerFor]="userMenu">
        <span class="material-icons">account_circle</span>
      </button>
      <mat-menu #userMenu="matMenu">
        <button mat-menu-item (click)="onLogout()">
          <span class="material-icons" style="font-size:18px;margin-right:8px;vertical-align:middle">logout</span>
          Logout
        </button>
      </mat-menu>
    </div>
  `,
  styles: [`
    .navbar {
      position: fixed; top: 0; left: 0; right: 0; z-index: 100;
      height: 64px;
      display: flex; align-items: center; padding: 0 20px;
      box-shadow: 0 2px 12px rgba(0,0,0,0.3);
      transition: background 0.3s ease;
    }
    .menu-btn {
      background: none; border: none; cursor: pointer; color: rgba(255,255,255,0.8);
      display: flex; align-items: center; padding: 8px; border-radius: 8px;
      transition: background 0.2s;
    }
    .menu-btn:hover { background: rgba(255,255,255,0.1); }
    .menu-btn .material-icons { font-size: 22px; }
    .brand {
      display: flex; align-items: center; gap: 8px; margin-left: 8px;
    }
    .brand-icon {
      font-size: 22px;
      background: linear-gradient(135deg, #e040fb, #7c4dff);
      -webkit-background-clip: text; -webkit-text-fill-color: transparent;
      background-clip: text;
    }
    .brand-text {
      font-size: 18px; font-weight: 800; color: white;
      letter-spacing: 0.3px; font-family: 'Plus Jakarta Sans', sans-serif;
    }
    .brand-sub {
      font-size: 10px; font-weight: 600; color: rgba(255,255,255,0.4);
      letter-spacing: 2.5px; text-transform: uppercase; margin-left: 2px;
    }
    .spacer { flex: 1; }
    .user-meta {
      display: flex; flex-direction: column; align-items: flex-end;
      gap: 2px; margin-right: 8px; line-height: 1.1;
      font-family: 'Plus Jakarta Sans', sans-serif;
    }
    .user-name {
      font-size: 14px; font-weight: 700; color: rgba(255,255,255,0.94);
      letter-spacing: 0.2px;
    }
    .user-role {
      font-size: 11px; font-weight: 600; color: rgba(255,255,255,0.58);
      letter-spacing: 0.2px;
    }
    .avatar-btn {
      background: none; border: none; cursor: pointer; color: rgba(255,255,255,0.8);
      display: flex; align-items: center; padding: 6px; border-radius: 50%;
      transition: background 0.2s;
    }
    .avatar-btn:hover { background: rgba(255,255,255,0.1); }
    .avatar-btn .material-icons { font-size: 28px; }
  `]
})
export class NavbarComponent implements OnInit {
  @Output() toggleSidebar = new EventEmitter<void>();

  get userName(): string {
    const d = this.tokenService.getDecodedToken();
    return d ? `${d.firstName} ${d.lastName}` : '';
  }

  get userRoleLabel(): string {
    const roleLabels: Record<string, string> = {
      SystemAdmin:        'System Admin',
      Manager:            'Manager',
      PayrollAdmin:       'Payroll Admin',
      RecruitmentManager: 'Recruitment Manager',
      Employee:           'Employee',
      Candidate:          'Candidate'
    };
    const priority = ['SystemAdmin', 'Manager', 'PayrollAdmin', 'RecruitmentManager', 'Employee', 'Candidate'];
    const roles = this.tokenService.getRoles();
    const role = priority.find(r => roles.includes(r)) ?? roles[0];
    return role ? (roleLabels[role] ?? role) : '';
  }

  get navGradient(): string {
    return 'linear-gradient(90deg, #1a1a2e 0%, #16213e 60%, #0f3460 100%)';
  }

  constructor(
    private tokenService: TokenService,
    private currentEmployee: CurrentEmployeeService,
    private store: Store,
    private router: Router
  ) {}

  ngOnInit(): void {
    // Trigger the shared profile load (no-op if already loaded by sidebar)
    this.currentEmployee.load();
  }

  onLogout(): void {
    this.currentEmployee.reset();
    this.store.dispatch(logout());
  }
}
