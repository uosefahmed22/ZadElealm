import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';

import { appEnvironment } from '../config/app-environment';
import { LearningApiService } from './learning-api.service';

describe('LearningApiService', () => {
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
});
