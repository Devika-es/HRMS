import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { Router } from '@angular/router';
import { TokenService } from '../../../core/services/token.service';

@Component({
  selector: 'app-setup-profile',
  standalone: true,
  imports: [CommonModule],
  template: `
    <main class="setup-page">
      <section class="setup-panel">
        <span class="material-icons">badge</span>
        <h1>Profile Setup Incomplete</h1>
        <p>Your employee profile has not been set up yet. Please contact your HR Administrator.</p>
        <p *ngIf="isSystemAdmin" class="admin-note">Run the user sync from the Employees page to fix this.</p>
        <button type="button" (click)="logout()">Logout</button>
      </section>
    </main>
  `,
  styles: [`
    .setup-page { min-height: 100vh; display: grid; place-items: center; background: #f8fafc; padding: 24px; }
    .setup-panel { width: min(460px, 100%); background: #fff; border: 1px solid #e2e8f0; border-radius: 8px; padding: 32px; text-align: center; box-shadow: 0 18px 45px rgba(15, 23, 42, .08); }
    .material-icons { font-size: 42px; color: #2563eb; }
    h1 { margin: 14px 0 10px; font-size: 24px; color: #0f172a; letter-spacing: 0; }
    p { margin: 0 0 16px; color: #475569; line-height: 1.5; }
    .admin-note { color: #0f766e; font-weight: 700; }
    button { border: 0; border-radius: 6px; padding: 10px 18px; background: #0f172a; color: #fff; font-weight: 700; cursor: pointer; }
  `]
})
export class SetupProfileComponent {
  readonly isSystemAdmin: boolean;

  constructor(private tokenService: TokenService, private router: Router) {
    this.isSystemAdmin = this.tokenService.getRoles().includes('SystemAdmin');
  }

  logout(): void {
    this.tokenService.clearTokens();
    this.router.navigate(['/auth/login']);
  }
}
