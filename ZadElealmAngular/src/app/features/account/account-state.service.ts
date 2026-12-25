import { Injectable, inject, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable } from 'rxjs';

import { AccountApiService } from '../../core/account/account-api.service';
import { UserProfileDto } from '../../core/account/account.models';
import { AuthSessionService } from '../../core/auth/auth-session.service';
import { ActionState } from '../../core/requests/action-state';
import { LoadState } from '../../core/requests/load-state';
import { AccountFormsService } from './account-forms.service';

export type AccountAction = 'profile' | 'password' | 'image' | 'email' | 'delete';

/** The profile and every account change. Only one change runs at a time across all sections. */
@Injectable()
export class AccountStateService {
  private readonly accountApi = inject(AccountApiService);
  private readonly session = inject(AuthSessionService);
  private readonly router = inject(Router);
  private readonly forms = inject(AccountFormsService);

  readonly loading = new LoadState();
  readonly action = new ActionState<AccountAction>();
  readonly profile = signal<UserProfileDto | null>(null);
  readonly imageError = signal(false);
  readonly selectedImage = signal<File | null>(null);
  readonly emailOtpSent = signal(false);
  readonly pendingEmail = signal('');
  readonly deleteConfirmationOpen = signal(false);
  readonly statusMessage = signal('');
  readonly errorMessage = signal('');
  readonly errorAction = signal<AccountAction | null>(null);

  /** Fills the forms the first time only, so a later refresh never replaces unsaved changes. */
  load(options: { silent?: boolean } = {}): void {
    this.loading.run(
      this.accountApi.getProfile(),
      ({ data }) => {
        if (!this.profile()) {
          this.forms.profile.setValue({
            displayName: data.displayName,
            phoneNumber: data.phoneNumber ?? '',
          });
        }
        this.profile.set(data);
        this.imageError.set(false);
      },
      options,
    );
  }

  saveProfile(displayName: string, phoneNumber: string | null): void {
    this.run('profile', this.accountApi.updateProfile({ displayName, phoneNumber }), (response) => {
      this.profile.update((profile) =>
        profile ? { ...profile, displayName, phoneNumber } : profile,
      );
      this.session.updateIdentity(
        displayName,
        this.profile()?.email ?? this.session.user()?.email ?? '',
      );
      this.statusMessage.set(response.message ?? 'تم حفظ بياناتك بنجاح.');
    });
  }

  changePassword(currentPassword: string, newPassword: string): void {
    const request = this.accountApi.changePassword({ currentPassword, newPassword });
    this.run('password', request, (response) => {
      this.forms.password.reset();
      this.statusMessage.set(response.message ?? 'تم تغيير كلمة المرور بنجاح.');
    });
  }

  uploadImage(file: File): void {
    this.run('image', this.accountApi.updateProfileImage(file), (response) => {
      this.selectedImage.set(null);
      this.statusMessage.set(response.message ?? 'تم تحديث الصورة الشخصية.');
      this.load({ silent: true });
    });
  }

  removeImage(): void {
    this.run('image', this.accountApi.removeProfileImage(), (response) => {
      this.profile.update((profile) => (profile ? { ...profile, imageUrl: null } : profile));
      this.imageError.set(false);
      this.statusMessage.set(response.message ?? 'تم حذف الصورة الشخصية.');
    });
  }

  sendEmailOtp(newEmail: string, password: string): void {
    this.run('email', this.accountApi.sendEmailOtp({ newEmail, password }), (response) => {
      this.pendingEmail.set(newEmail);
      this.emailOtpSent.set(true);
      this.statusMessage.set(response.message ?? 'أرسلنا رمز التحقق إلى البريد الجديد.');
    });
  }

  confirmEmail(token: string): void {
    const request = this.accountApi.updateEmail({ newEmail: this.pendingEmail(), token });
    this.run('email', request, () => this.leaveToLogin('emailChanged'));
  }

  resetEmailChange(): void {
    this.emailOtpSent.set(false);
    this.pendingEmail.set('');
    this.forms.email.reset();
    this.clearMessages();
  }

  openDeleteConfirmation(): void {
    if (this.action.isPending()) return;
    this.clearMessages();
    this.forms.deleteAccount.reset();
    this.deleteConfirmationOpen.set(true);
  }

  closeDeleteConfirmation(): void {
    if (this.action.isPendingFor('delete')) return;
    this.deleteConfirmationOpen.set(false);
    this.forms.deleteAccount.reset();
  }

  deleteAccount(password: string): void {
    this.run('delete', this.accountApi.deleteAccount(password), () =>
      this.leaveToLogin('accountDeleted'),
    );
  }

  clearMessages(): void {
    this.statusMessage.set('');
    this.errorMessage.set('');
    this.errorAction.set(null);
  }

  fail(action: AccountAction, message: string): void {
    this.statusMessage.set('');
    this.errorAction.set(action);
    this.errorMessage.set(message);
  }

  private run<T>(action: AccountAction, request: Observable<T>, success: (value: T) => void): void {
    this.clearMessages();
    this.action.run(action, request, {
      success,
      failure: (error) => this.fail(action, error.message),
    });
  }

  private leaveToLogin(reason: 'emailChanged' | 'accountDeleted'): void {
    this.session.clearSession();
    void this.router.navigate(['/login'], { queryParams: { [reason]: 'true' } });
  }
}
