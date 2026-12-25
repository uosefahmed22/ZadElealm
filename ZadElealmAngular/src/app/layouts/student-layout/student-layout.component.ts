import {
  ChangeDetectionStrategy,
  Component,
  DestroyRef,
  HostListener,
  OnInit,
  inject,
  signal,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { Router, RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

import { AuthFacadeService } from '../../core/auth/auth-facade.service';
import { AuthSessionService } from '../../core/auth/auth-session.service';
import { AchievementStateService } from '../../core/achievements/achievement-state.service';
import { NotificationStateService } from '../../core/notifications/notification-state.service';
import { ArabicNumberPipe } from '../../shared/pipes/arabic-number.pipe';
import { AccountPanelComponent } from './parts/account-panel.component';
import { NotificationPanelComponent } from './parts/notification-panel.component';

@Component({
  selector: 'app-student-layout',
  imports: [
    RouterLink,
    RouterLinkActive,
    RouterOutlet,
    ArabicNumberPipe,
    NotificationPanelComponent,
    AccountPanelComponent,
  ],
  providers: [NotificationStateService],
  templateUrl: './student-layout.component.html',
  styleUrl: './student-layout.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
})
export class StudentLayoutComponent implements OnInit {
  private readonly authFacade = inject(AuthFacadeService);
  private readonly router = inject(Router);
  private readonly notificationState = inject(NotificationStateService);
  private readonly destroyRef = inject(DestroyRef);

  readonly session = inject(AuthSessionService);
  readonly achievementState = inject(AchievementStateService);
  readonly isLoggingOut = signal(false);
  readonly unreadCount = this.notificationState.unreadCount;
  readonly notificationOpen = signal(false);
  readonly accountMenuOpen = signal(false);

  ngOnInit(): void {
    this.notificationState.load();
    this.achievementState
      .load()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({ error: () => undefined });
  }

  @HostListener('document:keydown.escape')
  closeFloatingPanels(): void {
    this.notificationOpen.set(false);
    this.accountMenuOpen.set(false);
  }

  @HostListener('document:click', ['$event'])
  closePanelsOnOutsideClick(event: MouseEvent): void {
    if (!(event.target instanceof Element)) return;
    if (!event.target.closest('.notification-center')) this.notificationOpen.set(false);
    if (!event.target.closest('.account-menu')) this.accountMenuOpen.set(false);
  }

  toggleNotifications(): void {
    const nextOpen = !this.notificationOpen();
    this.accountMenuOpen.set(false);
    this.notificationOpen.set(nextOpen);
    if (nextOpen) this.notificationState.load();
  }

  toggleAccountMenu(): void {
    const nextOpen = !this.accountMenuOpen();
    this.notificationOpen.set(false);
    this.accountMenuOpen.set(nextOpen);
  }

  closeAccountMenu(): void {
    this.accountMenuOpen.set(false);
  }

  closeNotifications(): void {
    this.notificationOpen.set(false);
  }

  logout(): void {
    if (this.isLoggingOut()) {
      return;
    }

    this.isLoggingOut.set(true);
    this.accountMenuOpen.set(false);
    this.authFacade.logout().subscribe({
      complete: () => void this.router.navigate(['/login']),
      error: () => {
        this.isLoggingOut.set(false);
        void this.router.navigate(['/login']);
      },
    });
  }
}
