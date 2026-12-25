import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';

import { appEnvironment } from '../config/app-environment';
import { LearningApiService } from './learning-api.service';

describe('learning domain API contracts', () => {
  let httpMock: HttpTestingController;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  function expectRequest(
    request: Observable<unknown>,
    method: string,
    path: string,
    body: unknown = null,
  ): void {
    request.subscribe();
    const pending = httpMock.expectOne(`${appEnvironment.apiBaseUrl}${path}`);
    expect(pending.request.method).toBe(method);
    expect(pending.request.body).toEqual(body);
    pending.flush({ statusCode: 200 });
  }

  it('loads courses and saves video progress', () => {
    const api = TestBed.inject(LearningApiService);
    expectRequest(api.getCourse(10), 'GET', '/Course/10');
    expectRequest(api.getCourseProgress(10), 'GET', '/VideoProgress/course/10');
    expectRequest(api.checkEligibility(10), 'GET', '/VideoProgress/check-eligibility/10');
    expectRequest(api.updateProgress(3, 42), 'POST', '/VideoProgress/update', {
      videoId: 3,
      watchedSeconds: 42,
    });
  });

  it('manages enrollment', () => {
    const api = TestBed.inject(LearningApiService);
    expectRequest(api.enroll(10), 'POST', '/Enrollment/10');
    expectRequest(api.getEnrolledCourses(), 'GET', '/Enrollment');
    expectRequest(api.unenroll(10), 'DELETE', '/Enrollment/10');
  });

  it('manages favorites', () => {
    const api = TestBed.inject(LearningApiService);
    expectRequest(api.getFavorites(), 'GET', '/Favorite');
    expectRequest(api.addFavorite(10), 'POST', '/Favorite/10');
    expectRequest(api.removeFavorite(10), 'DELETE', '/Favorite/10');
  });

  it('manages ratings', () => {
    const api = TestBed.inject(LearningApiService);
    expectRequest(api.canRate(10), 'GET', '/Rating/can-rate/10');
    expectRequest(api.addRating(10, 5), 'POST', '/Rating', { courseId: 10, value: 5 });
  });

  it('manages reviews', () => {
    const api = TestBed.inject(LearningApiService);
    expectRequest(api.addReview(10, 'مراجعة'), 'POST', '/Review', {
      courseId: 10,
      reviewText: 'مراجعة',
    });
    expectRequest(api.deleteReview(15), 'DELETE', '/Review/15');
    expectRequest(api.toggleReviewLike(15), 'POST', '/Review/15/like');
  });

  it('manages replies', () => {
    const api = TestBed.inject(LearningApiService);
    expectRequest(api.getReplies(15), 'GET', '/Reply/review/15');
    expectRequest(api.addReply(15, 'رد'), 'POST', '/Reply/review/15', { replyText: 'رد' });
    expectRequest(api.toggleReplyLike(24), 'POST', '/Reply/24/like');
    expectRequest(api.deleteReply(24), 'DELETE', '/Reply/24');
  });
});
