import { ChangeDetectionStrategy, Component, computed, inject, input } from '@angular/core';

import { UserProfileDto } from '../../../core/account/account.models';
import { AccountStateService } from '../account-state.service';

const acceptedImageTypes = new Set(['image/jpeg', 'image/png']);
const maxImageBytes = 5 * 1024 * 1024;

/** Who the account belongs to, and the profile picture. */
@Component({
  selector: 'section[app-account-summary]',
  templateUrl: './account-summary.component.html',
  styleUrls: ['../account-parts.scss', './account-summary.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountSummaryComponent {
  private readonly state = inject(AccountStateService);

  readonly profile = input.required<UserProfileDto>();

  readonly imageError = this.state.imageError;
  readonly isBusy = this.state.action.isPending;
  readonly isChangingImage = computed(() => this.state.action.isPendingFor('image'));
  readonly selectedImageName = computed(() => this.state.selectedImage()?.name ?? '');
  readonly errorMessage = computed(() =>
    this.state.errorAction() === 'image' ? this.state.errorMessage() : '',
  );
  readonly initials = computed(() => {
    const name = this.profile().displayName.trim();
    return name
      ? name
          .split(/\s+/)
          .slice(0, 2)
          .map((part) => part[0])
          .join('')
      : 'ز';
  });

  selectImage(event: Event): void {
    const input = event.target as HTMLInputElement;
    const file = input.files?.[0] ?? null;
    this.state.clearMessages();
    if (!file) {
      this.state.selectedImage.set(null);
      return;
    }
    if (!acceptedImageTypes.has(file.type)) {
      this.state.fail('image', 'اختر صورة بصيغة PNG أو JPG فقط.');
      input.value = '';
      return;
    }
    if (file.size > maxImageBytes) {
      this.state.fail('image', 'حجم الصورة يجب ألا يتجاوز ٥ ميجابايت.');
      input.value = '';
      return;
    }
    this.state.selectedImage.set(file);
  }

  uploadImage(): void {
    const file = this.state.selectedImage();
    if (!file || this.isBusy()) return;
    this.state.uploadImage(file);
  }

  removeImage(): void {
    if (this.isBusy()) return;
    this.state.removeImage();
  }
}
