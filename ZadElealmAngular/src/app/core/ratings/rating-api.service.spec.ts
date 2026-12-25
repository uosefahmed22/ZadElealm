import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';

import { appEnvironment } from '../config/app-environment';
import { RatingApiService } from './rating-api.service';

describe('RatingApiService', () => {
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

  it('manages ratings', () => {
    const api = TestBed.inject(RatingApiService);
    expectRequest(api.canRate(10), 'GET', '/Rating/can-rate/10');
    expectRequest(api.addRating(10, 5), 'POST', '/Rating', { courseId: 10, value: 5 });
  });
});
