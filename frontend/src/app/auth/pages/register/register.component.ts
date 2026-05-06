import { Component } from '@angular/core';
import { FormBuilder, FormGroup, Validators } from '@angular/forms';
import { Router } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AuthService } from '../../services/auth.service';
import { TokenService } from '../../../core/services/token.service';

@Component({
  selector: 'app-register',
  standalone: false,
  templateUrl: './register.component.html',
  styleUrls: ['./register.component.css']
})
export class RegisterComponent {
  form: FormGroup;
  loading = false;
  hide = true;

  get passwordStrength(): number {
    const v = this.form.get('password')?.value ?? '';
    let score = 0;
    if (v.length >= 8) score++;
    if (/[A-Z]/.test(v)) score++;
    if (/[0-9]/.test(v)) score++;
    if (/[^A-Za-z0-9]/.test(v)) score++;
    return score;
  }

  get strengthLabel(): string {
    const s = this.passwordStrength;
    if (s <= 1) return 'Weak';
    if (s === 2) return 'Fair';
    if (s === 3) return 'Good';
    return 'Strong';
  }

  get strengthClass(): string {
    const s = this.passwordStrength;
    if (s <= 1) return 'weak';
    if (s === 2) return 'fair';
    if (s === 3) return 'good';
    return 'strong';
  }

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private tokenService: TokenService,
    private router: Router,
    private snackBar: MatSnackBar
  ) {
    this.form = this.fb.group({
      firstName: ['', Validators.required],
      lastName:  ['', Validators.required],
      email:     ['', [Validators.required, Validators.email]],
      password:  ['', [Validators.required, Validators.minLength(8)]],
      confirmPassword: ['', Validators.required],
      phoneNumber: ['']
    }, { validators: group => {
      const password = group.get('password')?.value;
      const confirm = group.get('confirmPassword')?.value;
      return password === confirm ? null : { passwordMismatch: true };
    }});
  }

  submit(): void {
    if (this.form.invalid) return;
    this.loading = true;
    const { confirmPassword, ...body } = this.form.value;
    this.authService.register(body).subscribe({
      next: result => {
        if (result.success) {
          const token = result.data?.token;
          if (token) this.tokenService.setTokens(token.accessToken, token.refreshToken);
          this.snackBar.open('Account created successfully. Browse open positions and apply to get started.', 'Close', { duration: 5000 });
          this.router.navigate(['/candidate/dashboard']);
        } else {
          this.snackBar.open(result.message || 'Registration failed', 'Close', { duration: 4000 });
          this.loading = false;
        }
      },
      error: err => {
        const msg = err.error?.message || err.error?.errors?.[0] || 'Registration failed';
        this.snackBar.open(msg, 'Close', { duration: 4000 });
        this.loading = false;
      }
    });
  }
}
