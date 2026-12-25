import { Location } from '@angular/common';
import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { AuthApiService } from '../../../core/auth/auth-api.service';
import { ActionState } from '../../../core/requests/action-state';
import { passwordMatchValidator } from '../../../shared/validators/password-match.validator';

@Component({
  selector: 'app-reset-password',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './reset-password.component.html',
  styleUrl: './reset-password.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class ResetPasswordComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly authApi = inject(AuthApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly resetToken = readResetToken(inject(Location).getState());
  // Leaving the page must not cancel a request the visitor already sent.
  private readonly submission = new ActionState({ outlivesOwner: true });

  readonly email = signal(this.route.snapshot.queryParamMap.get('email') ?? '');
  readonly hidePassword = signal(true);
  readonly hideConfirmPassword = signal(true);
  readonly isSubmitting = this.submission.isPending;
  /** Without the emailed code first, the server refuses any new password. */
  readonly codeIsMissing = !this.resetToken;
  readonly successMessage = signal('');
  readonly serverMessage = signal('');

  readonly form = this.formBuilder.nonNullable.group(
    {
      email: [this.email(), [Validators.required, Validators.email]],
      newPassword: ['', [Validators.required, Validators.minLength(8)]],
      confirmPassword: ['', [Validators.required]],
    },
    { validators: [passwordMatchValidator('newPassword', 'confirmPassword')] },
  );

  submit(): void {
    if (this.codeIsMissing) return;
    if (this.form.invalid || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.serverMessage.set('');

    const request = { ...this.form.getRawValue(), resetToken: this.resetToken };
    this.submission.run('submit', this.authApi.resetPassword(request), {
      success: (response) => {
        this.successMessage.set(response.message ?? 'تم تغيير كلمة المرور بنجاح.');
        void this.router.navigate(['/login']);
      },
      failure: (error) => {
        this.serverMessage.set(error.message);
      },
    });
  }

  get confirmPasswordMessage(): string {
    return this.form.hasError('passwordMismatch') && this.form.controls.confirmPassword.touched
      ? 'كلمتا المرور غير متطابقتين.'
      : '';
  }
}

function readResetToken(state: unknown): string {
  const token = (state as { resetToken?: unknown } | null)?.resetToken;
  return typeof token === 'string' ? token : '';
}
