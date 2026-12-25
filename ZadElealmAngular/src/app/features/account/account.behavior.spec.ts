import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { appEnvironment } from '../../core/config/app-environment';
import { AccountComponent } from './account.component';

/** Drives the page only through its DOM and real HTTP requests, independent of its internals. */
describe('Account page behavior', () => {
  const accountUrl = `${appEnvironment.apiBaseUrl}/Account`;
  let http: HttpTestingController;
  let fixture: ComponentFixture<AccountComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AccountComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(AccountComponent);
    fixture.detectChanges();
    loadProfile();
  });

  function loadProfile(imageUrl: string | null = 'https://img.test/a.jpg'): void {
    http.expectOne(`${accountUrl}/get-User-Profile`).flush({
      statusCode: 200,
      data: {
        id: '1',
        displayName: 'يوسف أحمد',
        email: 'user@test.com',
        imageUrl,
        userName: 'user',
        phoneNumber: null,
      },
    });
    fixture.detectChanges();
  }

  function all(selector: string): HTMLElement[] {
    return Array.from(fixture.nativeElement.querySelectorAll(selector));
  }

  function button(label: string): HTMLButtonElement {
    return all('button').find((item) => item.textContent?.includes(label)) as HTMLButtonElement;
  }

  function click(label: string): void {
    button(label).click();
    fixture.detectChanges();
  }

  function type(selector: string, value: string): void {
    const field = fixture.nativeElement.querySelector(selector) as HTMLInputElement;
    field.value = value;
    field.dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  function chooseImage(name: string, contentType: string): void {
    const input = fixture.nativeElement.querySelector('#profile-image') as HTMLInputElement;
    Object.defineProperty(input, 'files', {
      configurable: true,
      value: [new File(['x'], name, { type: contentType })],
    });
    input.dispatchEvent(new Event('change'));
    fixture.detectChanges();
  }

  it('locks every other section while one action is running', () => {
    click('حفظ البيانات');

    expect(button('جارٍ الحفظ…').disabled).toBe(true);
    expect(button('تغيير كلمة المرور').disabled).toBe(true);
    expect(button('إرسال رمز التحقق').disabled).toBe(true);
    expect(button('حذف الصورة').disabled).toBe(true);
    click('إغلاق حسابي');
    expect(all('.confirmation-dialog')).toHaveLength(0);

    http.expectOne(`${accountUrl}/update-profile`).flush({ statusCode: 200, message: 'تم الحفظ' });
    fixture.detectChanges();
    expect(all('.message--success')[0].textContent).toBe('تم الحفظ');
    expect(button('تغيير كلمة المرور').disabled).toBe(false);
  });

  it('shows a failure only inside its own section and clears it with the next action', () => {
    type('#current-password', 'Old-password1');
    type('#new-password', 'New-password1');
    type('#confirm-password', 'New-password1');
    click('تغيير كلمة المرور');
    http
      .expectOne(`${accountUrl}/change-password`)
      .flush({ message: 'كلمة المرور خاطئة' }, { status: 400, statusText: 'bad' });
    fixture.detectChanges();

    expect(all('.message--error')).toHaveLength(1);
    expect(button('تغيير كلمة المرور').closest('form')?.textContent).toContain('كلمة المرور خاطئة');

    click('حفظ البيانات');
    expect(all('.message--error')).toHaveLength(0);
    http.expectOne(`${accountUrl}/update-profile`);
  });

  it('explains a mismatched password confirmation without calling the server', () => {
    type('#current-password', 'Old-password1');
    type('#new-password', 'New-password1');
    type('#confirm-password', 'different');

    click('تغيير كلمة المرور');

    http.expectNone(`${accountUrl}/change-password`);
    expect(all('.message--error')[0].textContent).toBe('تأكيد كلمة المرور غير مطابق.');
  });

  it('rejects a name that is not Arabic', () => {
    type('#display-name', 'Youssef');
    click('حفظ البيانات');

    http.expectNone(`${accountUrl}/update-profile`);
    expect(all('.field-error')[0].textContent).toBe('أدخل اسمًا عربيًا من حرفين على الأقل.');
  });

  it('uploads the chosen image then refreshes the profile without the loading skeleton', () => {
    chooseImage('avatar.png', 'image/png');
    expect(all('.file-name')[0].textContent).toBe('avatar.png');

    click('رفع الصورة');
    http.expectOne(`${accountUrl}/update-profile-image`).flush({ statusCode: 200 });
    fixture.detectChanges();

    expect(all('.skeleton-card')).toHaveLength(0);
    expect(all('.file-name')).toHaveLength(0);
    loadProfile('https://img.test/new.jpg');
    expect(fixture.nativeElement.querySelector('.avatar img').src).toBe('https://img.test/new.jpg');
  });

  it('falls back to the initials after removing the image or when it fails to load', () => {
    fixture.nativeElement.querySelector('.avatar img').dispatchEvent(new Event('error'));
    fixture.detectChanges();
    expect(all('.avatar')[0].textContent?.trim()).toBe('يأ');

    click('حذف الصورة');
    const removal = http.expectOne(`${accountUrl}/update-profile-image`);
    expect(removal.request.body).toBeNull();
    removal.flush({ statusCode: 200 });
    fixture.detectChanges();
    expect(button('حذف الصورة')).toBeUndefined();
    expect(all('.message--success')[0].textContent).toBe('تم حذف الصورة الشخصية.');
  });

  it('starts the email change over when another address is needed', () => {
    type('#new-email', 'New@Test.com');
    type('#email-password', 'Password123!');
    click('إرسال رمز التحقق');
    const request = http.expectOne(`${accountUrl}/send-email-otp`);
    expect(request.request.body).toEqual({ newEmail: 'new@test.com', password: 'Password123!' });
    request.flush({ statusCode: 200 });
    fixture.detectChanges();
    expect(all('.otp-note')[0].textContent).toContain('new@test.com');

    click('استخدام بريد آخر');

    expect((fixture.nativeElement.querySelector('#new-email') as HTMLInputElement).value).toBe('');
    expect(all('.message--success')).toHaveLength(0);
  });

  it('keeps the closing dialog open while the account is being closed', () => {
    click('إغلاق حسابي');
    type('#delete-password', 'Password123!');
    type('#delete-confirmation', 'حذف حسابي');
    click('تأكيد إغلاق الحساب');

    expect(button('جارٍ إغلاق الحساب…').disabled).toBe(true);
    expect(button('تراجع').disabled).toBe(true);

    http
      .expectOne(`${accountUrl}/delete-account`)
      .flush({ message: 'كلمة المرور خاطئة' }, { status: 400, statusText: 'bad' });
    fixture.detectChanges();
    expect(all('.confirmation-dialog .message--error')[0].textContent).toBe('كلمة المرور خاطئة');

    click('تراجع');
    expect(all('.confirmation-dialog')).toHaveLength(0);
  });
});
