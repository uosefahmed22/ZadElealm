import { toSignal } from '@angular/core/rxjs-interop';
import { ChangeDetectionStrategy, Component, computed, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { startWith } from 'rxjs';

import { AuthApiService } from '../../../core/auth/auth-api.service';
import { ActionState } from '../../../core/requests/action-state';
import { arabicNameValidator } from '../../../shared/validators/arabic-name.validator';

@Component({
  selector: 'app-register',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './register.component.html',
  styleUrl: './register.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class RegisterComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly authApi = inject(AuthApiService);
  private readonly router = inject(Router);
  // Leaving the page must not cancel a request the visitor already sent.
  private readonly submission = new ActionState({ outlivesOwner: true });

  readonly hidePassword = signal(true);
  readonly isSubmitting = this.submission.isPending;
  readonly successMessage = signal('');
  readonly serverMessage = signal('');
  readonly serverErrors = signal<string[]>([]);

  readonly form = this.formBuilder.nonNullable.group({
    displayName: ['', [Validators.required, arabicNameValidator()]],
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required, Validators.minLength(8)]],
  });

  private readonly passwordValue = toSignal(
    this.form.controls.password.valueChanges.pipe(startWith(this.form.controls.password.value)),
    { initialValue: '' },
  );
  readonly passwordStrength = computed<0 | 1 | 2 | 3>(() => {
    const value = this.passwordValue();
    if (!value) return 0;
    if (value.length < 8) return 1;
    if (/[A-Za-z]/.test(value) && /\d/.test(value)) return 3;
    return 2;
  });
  readonly passwordStrengthLabel = computed(
    () => ['لم تُكتب بعد', 'ضعيفة', 'متوسطة', 'جيدة'][this.passwordStrength()],
  );

  submit(): void {
    if (this.form.invalid || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.serverMessage.set('');
    this.serverErrors.set([]);

    this.submission.run('submit', this.authApi.register(this.form.getRawValue()), {
      success: (response) => {
        this.successMessage.set(response.message ?? 'تم إنشاء الحساب بنجاح.');
        void this.router.navigate(['/confirm-email'], {
          queryParams: { email: this.form.controls.email.value, registered: true },
        });
      },
      failure: (error) => {
        this.serverMessage.set(error.message);
        this.serverErrors.set(error.errors);
      },
    });
  }

  togglePasswordVisibility(): void {
    this.hidePassword.update((value) => !value);
  }

  getError(controlName: 'displayName' | 'email' | 'password'): string {
    const control = this.form.controls[controlName];
    if (!control.touched || !control.errors) {
      return '';
    }

    if (control.errors['required']) {
      return 'هذا الحقل مطلوب.';
    }

    if (control.errors['email']) {
      return 'أدخل بريدًا إلكترونيًا صحيحًا.';
    }

    if (control.errors['minlength']) {
      return 'كلمة المرور يجب ألا تقل عن ٨ أحرف.';
    }

    if (control.errors['arabicName']) {
      return 'الاسم يجب أن يكون باللغة العربية فقط.';
    }

    return 'البيانات المدخلة غير صحيحة.';
  }
}
