import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';

import { appEnvironment } from '../config/app-environment';
import { EnrollmentApiService } from './enrollment-api.service';

describe('EnrollmentApiService', () => {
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

  it('manages enrollment', () => {
    const api = TestBed.inject(EnrollmentApiService);
    expectRequest(api.enroll(10), 'POST', '/Enrollment/10');
    expectRequest(api.getEnrolledCourses(), 'GET', '/Enrollment');
    expectRequest(api.unenroll(10), 'DELETE', '/Enrollment/10');
  });
});
