import { AbstractControl, ValidationErrors } from '@angular/forms';

export function passwordStrengthValidator(control: AbstractControl): ValidationErrors | null {
  const value: string = control.value ?? '';
  if (!value) return null;

  const hasUpper = /[A-Z]/.test(value);
  const hasLower = /[a-z]/.test(value);
  const hasDigit = /[0-9]/.test(value);
  const hasSpecial = /[!@#$%^&*]/.test(value);
  const isLong = value.length >= 8;

  if (hasUpper && hasLower && hasDigit && hasSpecial && isLong) return null;

  return {
    passwordStrength: {
      hasUpper, hasLower, hasDigit, hasSpecial, isLong
    }
  };
}
