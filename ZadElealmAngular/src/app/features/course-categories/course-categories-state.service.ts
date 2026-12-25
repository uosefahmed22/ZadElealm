import { Injectable, inject, signal } from '@angular/core';

import { CatalogApiService } from '../../core/catalog/catalog-api.service';
import { CategoryDto } from '../../core/catalog/catalog.models';
import { LoadState } from '../../core/requests/load-state';

@Injectable()
export class CourseCategoriesStateService {
  private readonly catalogApi = inject(CatalogApiService);

  readonly loading = new LoadState();
  readonly categories = signal<readonly CategoryDto[]>([]);

  load(): void {
    this.loading.run(this.catalogApi.getCategories(), (response) =>
      this.categories.set(response.data),
    );
  }
}
