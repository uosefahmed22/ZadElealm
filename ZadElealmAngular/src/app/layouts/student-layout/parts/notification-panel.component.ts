import { ChangeDetectionStrategy, Component, inject, output } from '@angular/core';

import { NotificationStateService } from '../../../core/notifications/notification-state.service';
import { UserNotificationDto } from '../../../core/notifications/notification.models';
import { ArabicDatePipe } from '../../../shared/pipes/arabic-date.pipe';
import { ArabicNumberPipe } from '../../../shared/pipes/arabic-number.pipe';
import { NotificationIconComponent } from './notification-icon.component';

@Component({
  selector: 'section[app-notification-panel]',
  imports: [ArabicDatePipe, ArabicNumberPipe, NotificationIconComponent],
  templateUrl: './notification-panel.component.html',
  styleUrl: './notification-panel.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class NotificationPanelComponent {
  private readonly state = inject(NotificationStateService);

  readonly closed = output<void>();

  readonly notifications = this.state.notifications;
  readonly unreadCount = this.state.unreadCount;
  readonly isLoading = this.state.loading.isLoading;
  readonly errorMessage = this.state.errorMessage;
  readonly isMarkingAll = this.state.isMarkingAll;
  readonly readingIds = this.state.reading.pendingKeys;
  readonly deletingIds = this.state.deletion.pendingKeys;

  markAsRead(notification: UserNotificationDto): void {
    this.state.markAsRead(notification);
  }

  markAllAsRead(): void {
    this.state.markAllAsRead();
  }

  delete(notification: UserNotificationDto): void {
    this.state.delete(notification);
  }
}
