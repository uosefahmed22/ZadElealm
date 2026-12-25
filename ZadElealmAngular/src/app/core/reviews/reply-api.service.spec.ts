import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';

import { appEnvironment } from '../config/app-environment';
import { ReplyApiService } from './reply-api.service';

describe('ReplyApiService', () => {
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

  it('manages replies', () => {
    const api = TestBed.inject(ReplyApiService);
    expectRequest(api.getReplies(15), 'GET', '/Reply/review/15');
    expectRequest(api.addReply(15, 'رد'), 'POST', '/Reply/review/15', { replyText: 'رد' });
    expectRequest(api.toggleReplyLike(24), 'POST', '/Reply/24/like');
    expectRequest(api.deleteReply(24), 'DELETE', '/Reply/24');
  });
});
