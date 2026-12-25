import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink } from '@angular/router';

import { CategoryDto } from '../../../core/catalog/catalog.models';

@Component({
  selector: 'footer[app-landing-footer]',
  imports: [RouterLink],
  templateUrl: './landing-footer.component.html',
  styleUrl: './landing-footer.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class LandingFooterComponent {
  readonly categories = input.required<readonly CategoryDto[]>();
  /** Emits the id of the page section to scroll to. */
  readonly navigate = output<string>();
}
