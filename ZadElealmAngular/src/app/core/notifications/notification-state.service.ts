import { Injectable, inject, signal } from '@angular/core';

import { ActionState } from '../requests/action-state';
import { LoadState } from '../requests/load-state';
import { NotificationApiService } from './notification-api.service';
import { UserNotificationDto } from './notification.models';

/** The student's notifications while the learning area is open. */
@Injectable()
export class NotificationStateService {
  private readonly notificationApi = inject(NotificationApiService);
  // Leaving must not cancel a change the student already made.
  private readonly markingAll = new ActionState({ outlivesOwner: true });

  readonly loading = new LoadState();
  readonly reading = new ActionState<number>({ outlivesOwner: true });
  readonly deletion = new ActionState<number>({ outlivesOwner: true });
  readonly notifications = signal<UserNotificationDto[]>([]);
  readonly unreadCount = signal(0);
  readonly errorMessage = this.loading.errorMessage;
  readonly isMarkingAll = this.markingAll.isPending;

  load(): void {
    this.loading.run(this.notificationApi.getNotifications(), ({ data }) => {
      this.notifications.set(data.notifications);
      this.unreadCount.set(data.unreadCount);
    });
  }

  markAsRead(notification: UserNotificationDto): void {
    if (notification.isRead || this.reading.isPending()) return;
    this.errorMessage.set('');
    this.reading.run(notification.id, this.notificationApi.markAsRead(notification.id), {
      success: () => {
        this.notifications.update((items) =>
          items.map((item) => (item.id === notification.id ? { ...item, isRead: true } : item)),
        );
        this.lowerUnreadCount();
      },
      failure: (error) => this.errorMessage.set(error.message),
    });
  }

  markAllAsRead(): void {
    if (this.unreadCount() === 0 || this.isMarkingAll()) return;
    this.errorMessage.set('');
    this.markingAll.run('submit', this.notificationApi.markAllAsRead(), {
      success: () => {
        this.notifications.update((items) => items.map((item) => ({ ...item, isRead: true })));
        this.unreadCount.set(0);
      },
      failure: (error) => this.errorMessage.set(error.message),
    });
  }

  delete(notification: UserNotificationDto): void {
    if (this.deletion.isPending()) return;
    this.errorMessage.set('');
    this.deletion.run(notification.id, this.notificationApi.deleteNotification(notification.id), {
      success: () => {
        this.notifications.update((items) => items.filter((item) => item.id !== notification.id));
        if (!notification.isRead) this.lowerUnreadCount();
      },
      failure: (error) => this.errorMessage.set(error.message),
    });
  }

  private lowerUnreadCount(): void {
    this.unreadCount.update((count) => Math.max(0, count - 1));
  }
}
