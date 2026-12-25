import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';

import { normalizeArabicDigits } from '../../../core/i18n/arabic-number-format.util';
import { AccountFormsService } from '../account-forms.service';
import { AccountStateService } from '../account-state.service';

/** Changes the sign-in email in two steps: ask for a code, then confirm it. */
@Component({
  selector: 'section[app-account-email-form]',
  imports: [ReactiveFormsModule],
  templateUrl: './account-email-form.component.html',
  styleUrls: ['../account-parts.scss', './account-email-form.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountEmailFormComponent {
  private readonly state = inject(AccountStateService);

  readonly form = inject(AccountFormsService).email;
  readonly otpSent = this.state.emailOtpSent;
  readonly pendingEmail = this.state.pendingEmail;
  readonly isBusy = this.state.action.isPending;
  readonly isSaving = computed(() => this.state.action.isPendingFor('email'));
  readonly errorMessage = computed(() =>
    this.state.errorAction() === 'email' ? this.state.errorMessage() : '',
  );

  sendOtp(): void {
    const { newEmail, password } = this.form.controls;
    if (newEmail.invalid || password.invalid || this.isBusy()) {
      newEmail.markAsTouched();
      password.markAsTouched();
      return;
    }

    const normalizedNewEmail = newEmail.value.trim().toLowerCase();
    if (normalizedNewEmail === this.state.profile()?.email.trim().toLowerCase()) {
      newEmail.markAsTouched();
      this.state.fail('email', 'البريد الجديد هو نفس بريدك الحالي. أدخل بريدًا مختلفًا.');
      return;
    }

    this.state.sendEmailOtp(normalizedNewEmail, password.value);
  }

  confirm(): void {
    const { token } = this.form.controls;
    if (!this.otpSent() || token.invalid || this.isBusy()) {
      token.markAsTouched();
      return;
    }

    this.state.confirmEmail(normalizeArabicDigits(token.value));
  }

  useAnotherEmail(): void {
    this.state.resetEmailChange();
  }
}
