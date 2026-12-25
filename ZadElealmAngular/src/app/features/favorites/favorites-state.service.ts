import { Injectable, inject, signal } from '@angular/core';

import { CourseDto } from '../../core/catalog/catalog.models';
import { FavoritesApiService } from '../../core/favorites/favorites-api.service';
import { ActionState } from '../../core/requests/action-state';
import { LoadState } from '../../core/requests/load-state';

@Injectable()
export class FavoritesStateService {
  private readonly favoritesApi = inject(FavoritesApiService);

  readonly loading = new LoadState();
  readonly removal = new ActionState<number>();
  readonly courses = signal<readonly CourseDto[]>([]);
  readonly statusMessage = signal('');

  load(): void {
    this.loading.run(this.favoritesApi.getFavorites(), (response) =>
      this.courses.set(response.data.courses),
    );
  }

  remove(course: CourseDto): void {
    if (this.removal.isPendingFor(course.id)) return;
    this.statusMessage.set('');
    this.removal.run(course.id, this.favoritesApi.removeFavorite(course.id), {
      success: () => {
        this.courses.update((courses) => courses.filter((item) => item.id !== course.id));
        this.statusMessage.set(`تم حذف ${course.name} من المفضلة.`);
      },
      failure: (error) => this.statusMessage.set(error.message),
    });
  }
}
