import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { appEnvironment } from '../../core/config/app-environment';
import { AccountComponent } from './account.component';

/** What the student typed, driven through the DOM and real HTTP requests. */
describe('Account page forms', () => {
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
    http.expectOne(`${accountUrl}/get-User-Profile`).flush(profile('https://img.test/old.jpg'));
    fixture.detectChanges();
  });

  function field(selector: string): HTMLInputElement {
    return fixture.nativeElement.querySelector(selector) as HTMLInputElement;
  }

  function type(selector: string, value: string): void {
    field(selector).value = value;
    field(selector).dispatchEvent(new Event('input'));
    fixture.detectChanges();
  }

  function click(label: string): void {
    const buttons: HTMLButtonElement[] = Array.from(
      fixture.nativeElement.querySelectorAll('button'),
    );
    buttons.find((item) => item.textContent?.includes(label))!.click();
    fixture.detectChanges();
  }

  function uploadImage(): void {
    Object.defineProperty(field('#profile-image'), 'files', {
      configurable: true,
      value: [new File(['x'], 'avatar.png', { type: 'image/png' })],
    });
    field('#profile-image').dispatchEvent(new Event('change'));
    fixture.detectChanges();
    click('رفع الصورة');
    http.expectOne(`${accountUrl}/update-profile-image`).flush({ statusCode: 200 });
  }

  function typeUnsavedChanges(): void {
    type('#display-name', 'يوسف محمد');
    type('#phone-number', '+201009876543');
    type('#new-email', 'new@test.com');
  }

  function expectUnsavedChanges(): void {
    expect(field('#display-name').value).toBe('يوسف محمد');
    expect(field('#phone-number').value).toBe('+201009876543');
    expect(field('#new-email').value).toBe('new@test.com');
  }

  it.each(['   ', ' ي '])('refuses the name "%s" that is too short once trimmed', (name) => {
    type('#display-name', name);

    click('حفظ البيانات');

    http.expectNone(`${accountUrl}/update-profile`);
    expect(fixture.nativeElement.querySelector('.field-error').textContent).toBe(
      'أدخل اسمًا عربيًا من حرفين على الأقل.',
    );
  });

  it('accepts a name with spaces around it and sends it trimmed', () => {
    type('#display-name', '  يوسف محمد ');

    click('حفظ البيانات');

    const { request } = http.expectOne(`${accountUrl}/update-profile`);
    expect(request.body).toEqual({ displayName: 'يوسف محمد', phoneNumber: null });
  });

  it('keeps unsaved changes when a new image is uploaded', () => {
    typeUnsavedChanges();

    uploadImage();
    http.expectOne(`${accountUrl}/get-User-Profile`).flush(profile('https://img.test/new.jpg'));
    fixture.detectChanges();

    expect(field('.avatar img').src).toBe('https://img.test/new.jpg');
    expectUnsavedChanges();
  });

  it('keeps unsaved changes when the refresh after the upload fails and is retried', () => {
    typeUnsavedChanges();

    uploadImage();
    http
      .expectOne(`${accountUrl}/get-User-Profile`)
      .flush(null, { status: 500, statusText: 'error' });
    fixture.detectChanges();
    click('إعادة المحاولة');
    http.expectOne(`${accountUrl}/get-User-Profile`).flush(profile('https://img.test/new.jpg'));
    fixture.detectChanges();

    expectUnsavedChanges();
  });
});

function profile(imageUrl: string) {
  return {
    statusCode: 200,
    data: {
      id: '1',
      displayName: 'يوسف أحمد',
      email: 'user@test.com',
      imageUrl,
      userName: 'user',
      phoneNumber: null,
    },
  };
}
