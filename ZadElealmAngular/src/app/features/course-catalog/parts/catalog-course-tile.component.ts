import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { CourseDto } from '../../../core/catalog/catalog.models';
import { CourseCardComponent } from '../../../shared/components/course-card/course-card.component';

@Component({
  selector: 'div[app-catalog-course-tile]',
  imports: [CourseCardComponent],
  templateUrl: './catalog-course-tile.component.html',
  styleUrl: './catalog-course-tile.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CatalogCourseTileComponent {
  readonly course = input.required<CourseDto>();
  readonly isFavorite = input.required<boolean>();
  readonly isFavoritePending = input.required<boolean>();
  readonly isEnrolled = input.required<boolean>();
  readonly isEnrolling = input.required<boolean>();
  readonly toggleFavorite = output<void>();
  readonly enroll = output<void>();
}
