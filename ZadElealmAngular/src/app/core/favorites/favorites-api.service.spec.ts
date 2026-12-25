import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { Observable } from 'rxjs';

import { appEnvironment } from '../config/app-environment';
import { FavoritesApiService } from './favorites-api.service';

describe('FavoritesApiService', () => {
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

  it('manages favorites', () => {
    const api = TestBed.inject(FavoritesApiService);
    expectRequest(api.getFavorites(), 'GET', '/Favorite');
    expectRequest(api.addFavorite(10), 'POST', '/Favorite/10');
    expectRequest(api.removeFavorite(10), 'DELETE', '/Favorite/10');
  });
});
