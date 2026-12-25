import { ChangeDetectionStrategy, Component, inject, signal } from '@angular/core';
import { FormBuilder, ReactiveFormsModule, Validators } from '@angular/forms';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';

import { AuthApiService } from '../../../core/auth/auth-api.service';
import { AuthSessionService } from '../../../core/auth/auth-session.service';
import { ActionState } from '../../../core/requests/action-state';

@Component({
  selector: 'app-login',
  imports: [ReactiveFormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LoginComponent {
  private readonly formBuilder = inject(FormBuilder);
  private readonly authApi = inject(AuthApiService);
  private readonly session = inject(AuthSessionService);
  private readonly router = inject(Router);
  private readonly route = inject(ActivatedRoute);
  // Leaving the page must not cancel a request the visitor already sent.
  private readonly submission = new ActionState({ outlivesOwner: true });

  readonly hidePassword = signal(true);
  readonly isSubmitting = this.submission.isPending;
  readonly successMessage = signal(this.initialSuccessMessage());
  readonly serverMessage = signal('');
  readonly serverErrors = signal<string[]>([]);
  readonly needsEmailConfirmation = signal(false);

  readonly form = this.formBuilder.nonNullable.group({
    email: ['', [Validators.required, Validators.email]],
    password: ['', [Validators.required]],
  });

  submit(): void {
    if (this.form.invalid || this.isSubmitting()) {
      this.form.markAllAsTouched();
      return;
    }

    this.serverMessage.set('');
    this.serverErrors.set([]);
    this.needsEmailConfirmation.set(false);

    this.submission.run('submit', this.authApi.login(this.form.getRawValue()), {
      success: (response) => {
        this.session.setSession(response.data);
        this.successMessage.set('تم تسجيل الدخول بنجاح.');
        const returnUrl = this.router.parseUrl(this.getSafeReturnUrl());
        void this.router.navigateByUrl(returnUrl);
      },
      failure: (error) => {
        this.serverMessage.set(error.message);
        this.serverErrors.set(error.errors);
        this.needsEmailConfirmation.set(error.status === 401 && error.message.includes('تأكيد'));
      },
    });
  }

  private getSafeReturnUrl(): string {
    const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
    return returnUrl?.startsWith('/') && !returnUrl.startsWith('//') ? returnUrl : '/app';
  }

  togglePasswordVisibility(): void {
    this.hidePassword.update((value) => !value);
  }

  private initialSuccessMessage(): string {
    if (this.route.snapshot.queryParamMap.get('accountDeleted') === 'true') {
      return 'تم إغلاق حسابك بنجاح، ولن تتمكن من تسجيل الدخول إليه مرة أخرى.';
    }
    if (this.route.snapshot.queryParamMap.get('emailChanged') === 'true') {
      return 'تم تحديث البريد الإلكتروني. سجّل الدخول بالبريد الجديد.';
    }
    return '';
  }

  getError(controlName: 'email' | 'password'): string {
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

    return 'البيانات المدخلة غير صحيحة.';
  }
}
