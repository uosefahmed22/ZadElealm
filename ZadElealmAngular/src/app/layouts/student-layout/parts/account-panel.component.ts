import { ChangeDetectionStrategy, Component, input, output } from '@angular/core';
import { RouterLink, RouterLinkActive } from '@angular/router';

@Component({
  selector: 'section[app-account-panel]',
  imports: [RouterLink, RouterLinkActive],
  templateUrl: './account-panel.component.html',
  styleUrl: './account-panel.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class AccountPanelComponent {
  readonly displayName = input.required<string | undefined>();
  readonly email = input.required<string | undefined>();
  readonly isLoggingOut = input.required<boolean>();
  readonly closed = output<void>();
  readonly logout = output<void>();
}
