import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { AuthApiService } from '../../../core/auth/auth-api.service';
import { normalizeArabicDigits } from '../../../core/i18n/arabic-number-format.util';
import { ActionState } from '../../../core/requests/action-state';

@Component({
  selector: 'app-verify-otp',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './verify-otp.component.html',
  styleUrl: './verify-otp.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class VerifyOtpComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly authApi = inject(AuthApiService);
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  // Leaving the page must not cancel a request the visitor already sent.
  private readonly submission = new ActionState({ outlivesOwner: true });

  readonly email = signal(this.route.snapshot.queryParamMap.get('email') ?? '');
  readonly isSubmitting = this.submission.isPending;
  readonly successMessage = signal('');
  readonly serverMessage = signal('');

  readonly form = this.formBuilder.nonNullable.group({
    email: [this.email(), [Validators.required, Validators.email]],
    otp: ['', [Validators.required, Validators.pattern(/^[0-9٠-٩]{4,8}$/)]],
  });

  submit(): void {
    if (this.form.invalid || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    const { email, otp } = this.form.getRawValue();
    this.serverMessage.set('');

    this.submission.run('submit', this.authApi.verifyOtp(email, normalizeArabicDigits(otp)), {
      success: (response) => {
        this.successMessage.set(response.message ?? 'تم التحقق من الرمز.');
        // The token travels outside the address, so it never lands in the history or a shared link.
        void this.router.navigate(['/reset-password'], {
          queryParams: { email },
          state: { resetToken: response.data.resetToken },
        });
      },
      failure: (error) => {
        this.serverMessage.set(error.message);
      },
    });
  }
}
