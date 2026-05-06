import { Component, signal, OnInit } from '@angular/core';
import { FormBuilder, FormGroup, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AuthService } from '../../services/auth.service';
import { passwordStrengthValidator } from '../../../shared/validators/password.validator';

function passwordMatchValidator(group: AbstractControl): ValidationErrors | null {
  const pw = group.get('newPassword')?.value;
  const confirm = group.get('confirmPassword')?.value;
  return pw && confirm && pw !== confirm ? { passwordMismatch: true } : null;
}

@Component({
  selector: 'app-reset-password',
  standalone: false,
  templateUrl: './reset-password.component.html',
  styleUrls: ['./reset-password.component.css']
})
export class ResetPasswordComponent implements OnInit {
  form: FormGroup;
  loading = signal(false);
  hideNew = true;
  hideConfirm = true;
  private token = '';

  constructor(
    private fb: FormBuilder,
    private route: ActivatedRoute,
    private router: Router,
    private authService: AuthService,
    private snackBar: MatSnackBar
  ) {
    this.form = this.fb.group({
      newPassword: ['', [Validators.required, passwordStrengthValidator]],
      confirmPassword: ['', Validators.required]
    }, { validators: passwordMatchValidator });
  }

  ngOnInit(): void {
    this.token = this.route.snapshot.queryParamMap.get('token') ?? '';
    if (!this.token) {
      this.snackBar.open('Invalid or missing reset token', 'Close', { duration: 4000 });
      this.router.navigate(['/auth/login']);
    }
  }

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    this.authService.resetPassword({
      token: this.token,
      newPassword: this.form.value.newPassword,
      confirmPassword: this.form.value.confirmPassword
    }).subscribe({
      next: () => {
        this.loading.set(false);
        this.snackBar.open('Password reset successful. Please log in.', 'Close', { duration: 4000 });
        this.router.navigate(['/auth/login']);
      },
      error: err => {
        this.loading.set(false);
        this.snackBar.open(err.error?.message ?? 'Failed to reset password', 'Close', { duration: 4000 });
      }
    });
  }
}
