import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { ControlContainer, FormGroupDirective, ReactiveFormsModule } from '@angular/forms';

/** The filter fields. The page owns the form group, set on the same `<form>` element. */
@Component({
  selector: 'form[app-catalog-filters]',
  imports: [ReactiveFormsModule],
  viewProviders: [{ provide: ControlContainer, useExisting: FormGroupDirective }],
  templateUrl: './catalog-filters.component.html',
  styleUrls: ['./catalog-button.scss', './catalog-filters.component.scss'],
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class CatalogFiltersComponent {
  readonly isLoading = input.required<boolean>();
  readonly resetFilters = output<void>();
}
