import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';

import { AccountFormsService } from '../account-forms.service';
import { AccountStateService } from '../account-state.service';

@Component({
  selector: 'section[app-account-password-form]',
  imports: [ReactiveFormsModule],
  templateUrl: './account-password-form.component.html',
  styleUrl: '../account-parts.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPasswordFormComponent {
  private readonly state = inject(AccountStateService);

  readonly form = inject(AccountFormsService).password;
  readonly isBusy = this.state.action.isPending;
  readonly isSaving = computed(() => this.state.action.isPendingFor('password'));
  readonly errorMessage = computed(() =>
    this.state.errorAction() === 'password' ? this.state.errorMessage() : '',
  );

  changePassword(): void {
    const value = this.form.getRawValue();
    const matches = value.newPassword === value.confirmPassword;
    if (this.form.invalid || !matches || this.isBusy()) {
      this.form.markAllAsTouched();
      if (!matches) this.state.fail('password', 'تأكيد كلمة المرور غير مطابق.');
      return;
    }

    this.state.changePassword(value.currentPassword, value.newPassword);
  }
}
