import { Location } from '@angular/common';
import { HttpErrorResponse } from '@angular/common/http';
import { Type } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { ActivatedRoute, Router, convertToParamMap, provideRouter } from '@angular/router';
import { Subject } from 'rxjs';

import { AuthApiService } from '../../core/auth/auth-api.service';
import { ConfirmEmailComponent } from './confirm-email/confirm-email.component';
import { ForgotPasswordComponent } from './forgot-password/forgot-password.component';
import { LoginComponent } from './login/login.component';
import { RegisterComponent } from './register/register.component';
import { ResetPasswordComponent } from './reset-password/reset-password.component';
import { VerifyOtpComponent } from './verify-otp/verify-otp.component';

interface AuthPage {
  name: string;
  component: Type<unknown>;
  method: string;
  fields: Record<string, string>;
  idle: string;
  pending: string;
  answer: object;
  leavesTo: string | null;
}

const email = 'student@test.com';
const password = 'Password123!';
const pages: AuthPage[] = [
  {
    name: 'login',
    component: LoginComponent,
    method: 'login',
    fields: { email, password },
    idle: 'دخول',
    pending: 'جارٍ تسجيل الدخول...',
    answer: { data: { displayName: 'طالب', email, token: 't', refreshToken: 'r' } },
    leavesTo: '/app',
  },
  {
    name: 'register',
    component: RegisterComponent,
    method: 'register',
    fields: { displayName: 'محمد أحمد', email, password },
    idle: 'إنشاء الحساب',
    pending: 'جارٍ إنشاء الحساب...',
    answer: { statusCode: 200 },
    leavesTo: '/confirm-email?email=student@test.com&registered=true',
  },
  {
    name: 'forgot password',
    component: ForgotPasswordComponent,
    method: 'forgotPassword',
    fields: { email },
    idle: 'إرسال الرمز',
    pending: 'جارٍ الإرسال...',
    answer: { statusCode: 200 },
    leavesTo: '/verify-otp?email=student@test.com',
  },
  {
    name: 'verify code',
    component: VerifyOtpComponent,
    method: 'verifyOtp',
    fields: { email, otp: '١٢٣٤' },
    idle: 'تحقق من الرمز',
    pending: 'جارٍ التحقق...',
    answer: { statusCode: 200, data: { resetToken: 'ticket' } },
    leavesTo: '/reset-password?email=student@test.com',
  },
  {
    name: 'reset password',
    component: ResetPasswordComponent,
    method: 'resetPassword',
    fields: { email, newPassword: password, confirmPassword: password },
    idle: 'حفظ كلمة المرور',
    pending: 'جارٍ الحفظ...',
    answer: { statusCode: 200 },
    leavesTo: '/login',
  },
  {
    name: 'confirm email',
    component: ConfirmEmailComponent,
    method: 'resendConfirmationEmail',
    fields: { email },
    idle: 'إعادة إرسال رسالة التفعيل',
    pending: 'جارٍ إعادة الإرسال...',
    answer: { statusCode: 200, message: 'أعدنا الإرسال' },
    leavesTo: null,
  },
];

describe.each(pages)('$name page', (page) => {
  let requests: Subject<unknown>[];
  let send: ReturnType<typeof vi.fn>;
  let destinations: string[];

  beforeEach(() => {
    sessionStorage.clear();
    requests = [];
    send = vi.fn(() => {
      const request = new Subject<unknown>();
      requests.push(request);
      return request.asObservable();
    });
    TestBed.configureTestingModule({
      providers: [
        provideRouter([]),
        {
          provide: ActivatedRoute,
          useValue: { snapshot: { queryParamMap: convertToParamMap({}) } },
        },
        { provide: AuthApiService, useValue: { [page.method]: send } },
      ],
    });
    TestBed.inject(Location).replaceState('', '', { resetToken: 'ticket' });
    destinations = [];
    const router = TestBed.inject(Router);
    vi.spyOn(router, 'navigateByUrl').mockImplementation((url) => {
      destinations.push(decodeURIComponent(url.toString()));
      return Promise.resolve(true);
    });
  });

  afterEach(() => sessionStorage.clear());

  async function fillAndSubmit() {
    const fixture = TestBed.createComponent(page.component);
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;
    for (const [name, value] of Object.entries(page.fields)) {
      const input = root.querySelector<HTMLInputElement>(`[formControlName="${name}"]`)!;
      input.value = value;
      input.dispatchEvent(new Event('input'));
    }
    const button = root.querySelector<HTMLButtonElement>('button[type="submit"]')!;
    button.click();
    await fixture.whenStable();
    return { fixture, root, button };
  }

  function answer(): void {
    requests[0].next(page.answer);
    requests[0].complete();
  }

  it('sends once and shows progress until the answer arrives', async () => {
    const { fixture, root, button } = await fillAndSubmit();

    expect(button.disabled).toBe(true);
    expect(button.textContent?.trim()).toBe(page.pending);
    root.querySelector('form')!.dispatchEvent(new Event('submit'));
    expect(send).toHaveBeenCalledOnce();

    answer();
    await fixture.whenStable();
    expect(button.disabled).toBe(false);
    expect(button.textContent?.trim()).toBe(page.idle);
    expect(root.querySelector('.alert.success')).not.toBeNull();
    expect(destinations).toEqual(page.leavesTo ? [page.leavesTo] : []);
  });

  it('shows the server message, then clears it on the next try', async () => {
    const { fixture, root, button } = await fillAndSubmit();

    requests[0].error(
      new HttpErrorResponse({ status: 400, error: { message: 'رسالة من الخادم', errors: [] } }),
    );
    await fixture.whenStable();
    expect(root.querySelector('.alert.error')?.textContent).toContain('رسالة من الخادم');
    expect(button.disabled).toBe(false);
    expect(destinations).toEqual([]);

    button.click();
    await fixture.whenStable();
    expect(send).toHaveBeenCalledTimes(2);
    expect(root.querySelector('.alert.error')).toBeNull();
  });

  it('explains a field after it is left invalid', async () => {
    const fixture = TestBed.createComponent(page.component);
    await fixture.whenStable();
    const root = fixture.nativeElement as HTMLElement;

    root.querySelector('[formControlName="email"]')!.dispatchEvent(new Event('blur'));
    await fixture.whenStable();

    expect(root.querySelectorAll('.field-error')).toHaveLength(1);
  });

  it('still finishes the request when the visitor leaves first', async () => {
    const { fixture } = await fillAndSubmit();

    fixture.destroy();
    expect(requests[0].observed).toBe(true);
    answer();
    expect(destinations).toEqual(page.leavesTo ? [page.leavesTo] : []);
  });
});
