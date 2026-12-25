import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CourseDto } from '../../core/catalog/catalog.models';
import { CourseCardComponent } from '../../shared/components/course-card/course-card.component';
import { FavoritesStateService } from './favorites-state.service';

@Component({
  selector: 'app-favorites',
  imports: [RouterLink, CourseCardComponent],
  providers: [FavoritesStateService],
  templateUrl: './favorites.component.html',
  styleUrl: './favorites.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class FavoritesComponent implements OnInit {
  private readonly state = inject(FavoritesStateService);

  readonly courses = this.state.courses;
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.loading.errorMessage;
  readonly statusMessage = this.state.statusMessage;
  readonly pendingIds = this.state.removal.pendingKeys;

  ngOnInit(): void {
    this.state.load();
  }

  retry(): void {
    this.state.load();
  }

  remove(course: CourseDto): void {
    this.state.remove(course);
  }
}
