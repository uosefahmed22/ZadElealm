import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';

import { AccountFormsService } from './account-forms.service';
import { AccountStateService } from './account-state.service';
import { AccountDeleteDialogComponent } from './sections/account-delete-dialog.component';
import { AccountEmailFormComponent } from './sections/account-email-form.component';
import { AccountPasswordFormComponent } from './sections/account-password-form.component';
import { AccountProfileFormComponent } from './sections/account-profile-form.component';
import { AccountSummaryComponent } from './sections/account-summary.component';

@Component({
  selector: 'app-account',
  imports: [
    AccountSummaryComponent,
    AccountProfileFormComponent,
    AccountPasswordFormComponent,
    AccountEmailFormComponent,
    AccountDeleteDialogComponent,
  ],
  providers: [AccountFormsService, AccountStateService],
  templateUrl: './account.component.html',
  styleUrls: ['./account-parts.scss', './account.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountComponent implements OnInit {
  private readonly state = inject(AccountStateService);

  readonly profile = this.state.profile;
  readonly isLoading = this.state.loading.isLoading;
  readonly loadError = this.state.loading.errorMessage;
  readonly statusMessage = this.state.statusMessage;
  readonly deleteConfirmationOpen = this.state.deleteConfirmationOpen;

  ngOnInit(): void {
    this.state.load();
  }

  retry(): void {
    this.state.load();
  }

  openDeleteConfirmation(): void {
    this.state.openDeleteConfirmation();
  }
}
