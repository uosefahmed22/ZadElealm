import { ChangeDetectionStrategy, Component, OnInit, inject } from '@angular/core';

import { LandingStateService } from './landing-state.service';
import { LandingCertificateComponent } from './sections/landing-certificate.component';
import { LandingCoursesComponent } from './sections/landing-courses.component';
import { LandingFaqComponent } from './sections/landing-faq.component';
import { LandingFeaturesComponent } from './sections/landing-features.component';
import { LandingFooterComponent } from './sections/landing-footer.component';
import { LandingHeaderComponent } from './sections/landing-header.component';
import { LandingHeroComponent } from './sections/landing-hero.component';
import { LandingJourneyComponent } from './sections/landing-journey.component';

@Component({
  selector: 'app-landing-page',
  imports: [
    LandingHeaderComponent,
    LandingHeroComponent,
    LandingFeaturesComponent,
    LandingJourneyComponent,
    LandingCoursesComponent,
    LandingCertificateComponent,
    LandingFaqComponent,
    LandingFooterComponent,
  ],
  providers: [LandingStateService],
  templateUrl: './landing-page.component.html',
  styleUrl: './landing-page.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingPageComponent implements OnInit {
  private readonly state = inject(LandingStateService);

  readonly courses = this.state.courses;
  readonly categories = this.state.categories;
  readonly featuredCourse = this.state.featuredCourse;
  readonly courseRegionState = this.state.courseRegionState;

  ngOnInit(): void {
    this.state.loadCourses();
    this.state.loadCategories();
  }

  retryCourses(): void {
    this.state.loadCourses();
  }
}
