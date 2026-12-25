import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { signal } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';

import { appEnvironment } from '../../../core/config/app-environment';
import { CourseDetailsStateService } from '../course-details-state.service';
import { CourseFeedbackStateService } from './course-feedback-state.service';
import { ReviewRepliesStateService } from './review-replies-state.service';
import { ReviewRepliesComponent } from './review-replies.component';

describe('ReviewRepliesComponent with two reviews opened together', () => {
  let http: HttpTestingController;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ReviewRepliesComponent],
      providers: [
        provideHttpClient(),
        provideHttpClientTesting(),
        ReviewRepliesStateService,
        { provide: CourseDetailsStateService, useValue: { isEnrolled: signal(true) } },
        { provide: CourseFeedbackStateService, useValue: { message: signal('') } },
      ],
    }).compileComponents();
    http = TestBed.inject(HttpTestingController);
  });

  function openReplies(reviewId: number): ComponentFixture<ReviewRepliesComponent> {
    TestBed.inject(ReviewRepliesStateService).toggleReplies(reviewId);
    const fixture = TestBed.createComponent(ReviewRepliesComponent);
    fixture.componentRef.setInput('reviewId', reviewId);
    fixture.componentRef.setInput('isEnrolled', true);
    return fixture;
  }

  function stateText(fixture: ComponentFixture<ReviewRepliesComponent>): string {
    fixture.detectChanges();
    return fixture.nativeElement.querySelector('.replies-state').textContent;
  }

  it('says a review has no replies only after its own answer arrives', () => {
    const first = openReplies(16);
    const second = openReplies(17);

    expect(stateText(first)).toBe('جارٍ تحميل الردود…');
    expect(stateText(second)).toBe('جارٍ تحميل الردود…');

    const replies = (id: number) =>
      http.expectOne(`${appEnvironment.apiBaseUrl}/Reply/review/${id}`);
    replies(16).flush({ statusCode: 200, data: [] });
    expect(stateText(first)).toBe('لا توجد ردود بعد.');
    expect(stateText(second)).toBe('جارٍ تحميل الردود…');

    replies(17).flush({ message: 'تعذر التحميل' }, { status: 500, statusText: 'error' });
    expect(stateText(second)).toBe('لا توجد ردود بعد.');
  });
});
