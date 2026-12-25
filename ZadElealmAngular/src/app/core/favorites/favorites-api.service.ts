import { HttpClient } from '@angular/common/http';
import { Injectable, inject } from '@angular/core';
import { Observable } from 'rxjs';

import { ApiDataResponseEnvelope, ApiResponseEnvelope } from '../api/api-error.models';
import { appEnvironment } from '../config/app-environment';
import { FavoriteCoursesData } from './favorites.models';

@Injectable({ providedIn: 'root' })
export class FavoritesApiService {
  private readonly http = inject(HttpClient);
  private readonly favoriteUrl = `${appEnvironment.apiBaseUrl}/Favorite`;

  getFavorites(): Observable<ApiDataResponseEnvelope<FavoriteCoursesData>> {
    return this.http.get<ApiDataResponseEnvelope<FavoriteCoursesData>>(this.favoriteUrl);
  }

  addFavorite(courseId: number): Observable<ApiResponseEnvelope> {
    return this.http.post<ApiResponseEnvelope>(`${this.favoriteUrl}/${courseId}`, null);
  }

  removeFavorite(courseId: number): Observable<ApiResponseEnvelope> {
    return this.http.delete<ApiResponseEnvelope>(`${this.favoriteUrl}/${courseId}`);
  }
}
