import { Component, signal } from '@angular/core';
import { FormBuilder, FormGroup, Validators, AbstractControl, ValidationErrors } from '@angular/forms';
import { MatSnackBar } from '@angular/material/snack-bar';
import { AuthService } from '../../services/auth.service';
import { passwordStrengthValidator } from '../../../shared/validators/password.validator';

function passwordMatchValidator(group: AbstractControl): ValidationErrors | null {
  const pw = group.get('newPassword')?.value;
  const confirm = group.get('confirmPassword')?.value;
  return pw && confirm && pw !== confirm ? { passwordMismatch: true } : null;
}

@Component({
  selector: 'app-change-password',
  standalone: false,
  templateUrl: './change-password.component.html',
  styleUrls: ['./change-password.component.css']
})
export class ChangePasswordComponent {
  form: FormGroup;
  loading = signal(false);
  hideCurrent = true;
  hideNew = true;
  hideConfirm = true;

  constructor(
    private fb: FormBuilder,
    private authService: AuthService,
    private snackBar: MatSnackBar
  ) {
    this.form = this.fb.group({
      currentPassword: ['', Validators.required],
      newPassword: ['', [Validators.required, passwordStrengthValidator]],
      confirmPassword: ['', Validators.required]
    }, { validators: passwordMatchValidator });
  }

  submit(): void {
    if (this.form.invalid) return;
    this.loading.set(true);
    const { currentPassword, newPassword, confirmPassword } = this.form.value;
    this.authService.changePassword({ currentPassword, newPassword, confirmPassword }).subscribe({
      next: () => {
        this.loading.set(false);
        this.snackBar.open('Password changed successfully.', 'Close', { duration: 4000 });
        this.form.reset();
      },
      error: err => {
        this.loading.set(false);
        const msg = err.error?.message ?? 'Failed to change password';
        // Surface the specific "wrong current password" message clearly
        if (msg.toLowerCase().includes('incorrect') || msg.toLowerCase().includes('wrong') || err.status === 400) {
          this.snackBar.open('Current password is incorrect.', 'Close', { duration: 4000 });
        } else {
          this.snackBar.open(msg, 'Close', { duration: 4000 });
        }
      }
    });
  }
}
