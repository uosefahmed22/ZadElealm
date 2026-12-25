import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';

import { appEnvironment } from '../config/app-environment';
import { ReviewApiService } from './review-api.service';

describe('ReviewApiService', () => {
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

  it('manages reviews', () => {
    const api = TestBed.inject(ReviewApiService);
    expectRequest(api.addReview(10, 'مراجعة'), 'POST', '/Review', {
      courseId: 10,
      reviewText: 'مراجعة',
    });
    expectRequest(api.deleteReview(15), 'DELETE', '/Review/15');
    expectRequest(api.toggleReviewLike(15), 'POST', '/Review/15/like');
  });
});
