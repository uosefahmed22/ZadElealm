import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CourseDto } from '../../../core/catalog/catalog.models';
import { CourseCardComponent } from '../../../shared/components/course-card/course-card.component';
import { CourseRegionState } from '../landing-state.service';

@Component({
  selector: 'section[app-landing-courses]',
  imports: [RouterLink, CourseCardComponent],
  templateUrl: './landing-courses.component.html',
  styleUrls: [
    './landing-eyebrow.scss',
    './landing-heading.scss',
    './landing-courses.component.scss',
  ],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingCoursesComponent {
  readonly state = input.required<CourseRegionState>();
  readonly courses = input.required<readonly CourseDto[]>();
  readonly retry = output<void>();

  readonly courseSkeletons = [1, 2, 3] as const;
}
