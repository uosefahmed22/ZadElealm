import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';

import { AccountFormsService } from '../account-forms.service';
import { AccountStateService } from '../account-state.service';

@Component({
  selector: 'section[app-account-profile-form]',
  imports: [ReactiveFormsModule],
  templateUrl: './account-profile-form.component.html',
  styleUrl: '../account-parts.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountProfileFormComponent {
  private readonly state = inject(AccountStateService);

  readonly form = inject(AccountFormsService).profile;
  readonly isBusy = this.state.action.isPending;
  readonly isSaving = computed(() => this.state.action.isPendingFor('profile'));
  readonly errorMessage = computed(() =>
    this.state.errorAction() === 'profile' ? this.state.errorMessage() : '',
  );

  save(): void {
    if (this.form.invalid || this.isBusy()) {
      this.form.markAllAsTouched();
      return;
    }

    const value = this.form.getRawValue();
    this.state.saveProfile(value.displayName.trim(), value.phoneNumber.trim() || null);
  }
}
