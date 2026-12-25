import { ChangeDetectionStrategy, Component, input } from '@angular/core';

import { NotificationType } from '../../../core/notifications/notification.models';

@Component({
  selector: 'span[app-notification-icon]',
  templateUrl: './notification-icon.component.html',
  styleUrl: './notification-icon.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationIconComponent {
  readonly type = input.required<NotificationType>();
}
