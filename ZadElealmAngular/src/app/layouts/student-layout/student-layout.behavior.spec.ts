import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';

import { appEnvironment } from '../../core/config/app-environment';
import { StudentLayoutComponent } from './student-layout.component';

/** Drives the header only through its DOM and real HTTP requests, independent of its internals. */
describe('Student layout behavior', () => {
  const notificationUrl = `${appEnvironment.apiBaseUrl}/Notification`;
  let http: HttpTestingController;
  let fixture: ComponentFixture<StudentLayoutComponent>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [StudentLayoutComponent],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(StudentLayoutComponent);
    fixture.detectChanges();
    loadNotifications();
  });

  function loadNotifications(): void {
    http.expectOne(notificationUrl).flush({
      statusCode: 200,
      data: { notifications: [notification(1), notification(2)], unreadCount: 2, totalCount: 2 },
    });
    fixture.detectChanges();
  }

  function all(selector: string): HTMLElement[] {
    return Array.from(fixture.nativeElement.querySelectorAll(selector));
  }

  function click(selector: string, index = 0): void {
    all(selector)[index].click();
    fixture.detectChanges();
  }

  function openPanel(): void {
    click('.notification-trigger');
    loadNotifications();
  }

  it('refreshes the list each time the panel opens, not when it closes', () => {
    click('.notification-trigger');
    expect(all('.notification-state')[0].textContent).toContain('جارٍ تحميل الإشعارات');
    loadNotifications();
    expect(all('.notification-list li.unread')).toHaveLength(2);

    click('.notification-trigger');
    expect(all('.notification-panel')).toHaveLength(0);
    http.expectNone(notificationUrl);
  });

  it('closes the panels with Escape and with a click elsewhere', () => {
    openPanel();
    document.dispatchEvent(new KeyboardEvent('keydown', { key: 'Escape' }));
    fixture.detectChanges();
    expect(all('.notification-panel')).toHaveLength(0);

    openPanel();
    click('.notification-heading strong');
    expect(all('.notification-panel')).toHaveLength(1);
    click('.app-main');
    expect(all('.notification-panel')).toHaveLength(0);
  });

  it('deletes an unread notification and lowers the unread count', () => {
    openPanel();
    click('.notification-delete');
    expect(all('.notification-delete')[0].textContent).toContain('جارٍ الحذف…');

    http.expectOne(`${notificationUrl}/1`).flush({ statusCode: 200 });
    fixture.detectChanges();

    expect(all('.notification-list li')).toHaveLength(1);
    expect(all('.notification-badge')[0].textContent).toBe('١');
  });

  it('shows the server error inside the panel and allows another try', () => {
    openPanel();
    click('.notification-actions button');
    http
      .expectOne(`${notificationUrl}/mark-as-read/1`)
      .flush({ message: 'تعذر التحديث' }, { status: 400, statusText: 'bad' });
    fixture.detectChanges();

    expect(all('.notification-state--error')[0].textContent?.trim()).toBe('تعذر التحديث');
    expect(all('.notification-list li.unread')).toHaveLength(2);
    expect((all('.notification-actions button')[0] as HTMLButtonElement).disabled).toBe(false);
  });

  it('keeps a change that was already sent when the student leaves', () => {
    openPanel();
    click('.notification-heading-actions button');
    const request = http.expectOne(`${notificationUrl}/mark-all-as-read`);

    fixture.destroy();

    expect(request.cancelled).toBe(false);
  });
});

function notification(id: number) {
  return {
    id,
    title: `إشعار ${id}`,
    description: 'تفاصيل',
    type: 0,
    createdAt: '2026-09-01T01:00:00Z',
    isRead: false,
  };
}
