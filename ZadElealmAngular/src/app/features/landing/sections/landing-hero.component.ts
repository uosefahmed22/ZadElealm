import { ChangeDetectionStrategy, Component, computed, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CourseDto } from '../../../core/catalog/catalog.models';
import { formatArabicNumber } from '../../../core/i18n/arabic-number-format.util';
import {
  youtubeIdFromThumbnail,
  youtubeThumbnailSrcSet,
} from '../../../shared/utils/youtube-thumbnail.util';

const fallbackImage = 'assets/brand/course-placeholder.svg';

@Component({
  selector: 'section[app-landing-hero]',
  imports: [RouterLink],
  templateUrl: './landing-hero.component.html',
  styleUrls: ['./landing-eyebrow.scss', './landing-hero.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingHeroComponent {
  readonly featuredCourse = input.required<CourseDto | null>();
  /** Emits the id of the page section to scroll to. */
  readonly navigate = output<string>();

  readonly featured = computed(() => {
    const course = this.featuredCourse();
    if (!course) return null;

    const image = course.imageUrl?.trim() || fallbackImage;
    const videoId = youtubeIdFromThumbnail(image);
    return {
      title: course.name,
      author: course.author,
      videoCountLabel: `${formatArabicNumber(course.courseVideosCount)} درسًا`,
      image,
      imageAlt: `صورة دورة ${course.name}`,
      imageSrcSet: youtubeThumbnailSrcSet(image),
      videoUrl: videoId ? `https://www.youtube.com/watch?v=${videoId}` : '/register',
    };
  });

  useCourseImageFallback(event: Event): void {
    if (!(event.target instanceof HTMLImageElement)) return;
    if (event.target.src.endsWith(fallbackImage)) return;

    event.target.removeAttribute('srcset');
    event.target.src = fallbackImage;
  }
}
