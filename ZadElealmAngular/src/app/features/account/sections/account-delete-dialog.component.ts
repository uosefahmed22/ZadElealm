import { ChangeDetectionStrategy, Component, computed, inject } from '@angular/core';
import { ReactiveFormsModule } from '@angular/forms';

import { AccountFormsService } from '../account-forms.service';
import { AccountStateService } from '../account-state.service';

@Component({
  selector: 'div[app-account-delete-dialog]',
  imports: [ReactiveFormsModule],
  templateUrl: './account-delete-dialog.component.html',
  styleUrls: ['../account-parts.scss', './account-delete-dialog.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountDeleteDialogComponent {
  private readonly state = inject(AccountStateService);

  readonly form = inject(AccountFormsService).deleteAccount;
  readonly confirmationText = 'حذف حسابي';
  readonly isDeleting = computed(() => this.state.action.isPendingFor('delete'));
  readonly errorMessage = computed(() =>
    this.state.errorAction() === 'delete' ? this.state.errorMessage() : '',
  );

  deleteAccount(): void {
    const value = this.form.getRawValue();
    const isConfirmed = value.confirmation.trim() === this.confirmationText;
    if (this.form.invalid || !isConfirmed || this.state.action.isPending()) {
      this.form.markAllAsTouched();
      if (!isConfirmed)
        this.state.fail('delete', `اكتب «${this.confirmationText}» كما هي للتأكيد.`);
      return;
    }

    this.state.deleteAccount(value.password);
  }

  close(): void {
    this.state.closeDeleteConfirmation();
  }
}
