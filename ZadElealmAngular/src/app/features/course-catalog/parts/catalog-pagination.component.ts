import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';

import { ArabicNumberPipe } from '../../../shared/pipes/arabic-number.pipe';

@Component({
  selector: 'nav[app-catalog-pagination]',
  imports: [ArabicNumberPipe],
  templateUrl: './catalog-pagination.component.html',
  styleUrl: './catalog-pagination.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CatalogPaginationComponent {
  readonly pages = input.required<readonly number[]>();
  readonly currentPage = input.required<number>();
  readonly hasPrevious = input.required<boolean>();
  readonly hasNext = input.required<boolean>();
  readonly pageChange = output<number>();
}
