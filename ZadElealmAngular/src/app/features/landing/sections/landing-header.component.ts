import { ViewportScroller } from '@angular/common';
import {
  AfterViewInit,
  ChangeDetectionStrategy,
  Component,
  ElementRef,
  HostListener,
  OnDestroy,
  inject,
  signal,
  viewChild,
} from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { NavigationEnd, Router, RouterLink } from '@angular/router';
import { filter } from 'rxjs';

interface NavItem {
  readonly label: string;
  readonly fragment: string;
}

/** The fixed header: page sections, the mobile menu, and scrolling to a section. */
@Component({
  selector: 'header[app-landing-header]',
  imports: [RouterLink],
  templateUrl: './landing-header.component.html',
  styleUrl: './landing-header.component.scss',
  changeDetection: ChangeDetectionStrategy.OnPush,
  host: {
    '[class.is-scrolled]': 'isScrolled()',
    '[class.menu-active]': 'mobileMenuOpen()',
  },
})
export class LandingHeaderComponent implements AfterViewInit, OnDestroy {
  private readonly navbar = inject<ElementRef<HTMLElement>>(ElementRef).nativeElement;
  private readonly menuToggle = viewChild.required<ElementRef<HTMLButtonElement>>('menuToggle');
  private readonly mainNavigation = viewChild.required<ElementRef<HTMLElement>>('mainNavigation');
  private readonly viewportScroller = inject(ViewportScroller);
  private resizeObserver?: ResizeObserver;
  private sectionObserver?: IntersectionObserver;
  private observedNavHeight = 0;
  private scrollFrame?: number;

  private readonly handleWindowScroll = (): void => {
    if (this.scrollFrame !== undefined) return;

    this.scrollFrame = requestAnimationFrame(() => {
      this.scrollFrame = undefined;
      this.updateScrolledState();
      this.updateActiveSectionFromPosition();
    });
  };

  readonly navItems: readonly NavItem[] = [
    { label: 'الرئيسية', fragment: 'home' },
    { label: 'الدورات', fragment: 'courses' },
    { label: 'الأسئلة الشائعة', fragment: 'faq' },
  ];

  readonly activeSection = signal('home');
  readonly mobileMenuOpen = signal(false);
  readonly isScrolled = signal(false);

  constructor() {
    inject(Router)
      .events.pipe(
        filter((event) => event instanceof NavigationEnd),
        takeUntilDestroyed(),
      )
      .subscribe(() => this.setMobileMenu(false));
  }

  ngAfterViewInit(): void {
    this.updateNavMetrics();

    if (typeof ResizeObserver !== 'undefined') {
      this.resizeObserver = new ResizeObserver(() => this.updateNavMetrics());
      this.resizeObserver.observe(this.navbar);
    }

    this.updateScrolledState();
    window.addEventListener('scroll', this.handleWindowScroll, { passive: true });
  }

  ngOnDestroy(): void {
    this.resizeObserver?.disconnect();
    this.sectionObserver?.disconnect();
    window.removeEventListener('scroll', this.handleWindowScroll);
    if (this.scrollFrame !== undefined) cancelAnimationFrame(this.scrollFrame);
    document.body.classList.remove('menu-open');
  }

  toggleMobileMenu(): void {
    this.setMobileMenu(!this.mobileMenuOpen(), this.mobileMenuOpen());
  }

  @HostListener('document:keydown', ['$event'])
  handleDocumentKeydown(event: KeyboardEvent): void {
    if (!this.mobileMenuOpen()) return;

    if (event.key === 'Escape') {
      event.preventDefault();
      this.setMobileMenu(false, true);
      return;
    }

    if (event.key !== 'Tab') return;

    const focusableElements = this.getMenuFocusableElements();
    if (focusableElements.length === 0) return;

    const first = focusableElements[0];
    const last = focusableElements[focusableElements.length - 1];
    const active = document.activeElement;

    if (event.shiftKey && active === first) {
      event.preventDefault();
      last.focus();
    } else if (!event.shiftKey && active === last) {
      event.preventDefault();
      first.focus();
    }
  }

  @HostListener('window:resize')
  closeMobileMenuAtDesktopWidth(): void {
    if (window.innerWidth >= 1024) this.setMobileMenu(false);
  }

  navigateToSection(fragment: string): void {
    this.setMobileMenu(false);

    requestAnimationFrame(() => {
      this.updateNavMetrics();
      const target = document.getElementById(fragment);
      if (!target) return;

      const top =
        target.getBoundingClientRect().top + window.scrollY - this.navbar.offsetHeight - 24;
      const reducedMotion = window.matchMedia('(prefers-reduced-motion: reduce)').matches;

      window.scrollTo({ top: Math.max(0, top), behavior: reducedMotion ? 'auto' : 'smooth' });
      history.replaceState(null, '', `#${fragment}`);
      this.activeSection.set(fragment);
    });
  }

  private updateNavMetrics(): void {
    const navHeight = this.navbar.offsetHeight;
    document.documentElement.style.setProperty('--nav-h', `${navHeight}px`);
    this.viewportScroller.setOffset([0, navHeight + 24]);

    if (navHeight !== this.observedNavHeight) {
      this.observedNavHeight = navHeight;
      this.setupSectionObserver(navHeight);
    }
  }

  private setupSectionObserver(navHeight: number): void {
    this.sectionObserver?.disconnect();
    if (typeof IntersectionObserver === 'undefined') return;

    this.sectionObserver = new IntersectionObserver(() => this.updateActiveSectionFromPosition(), {
      rootMargin: `-${navHeight + 40}px 0px -60% 0px`,
      threshold: [0, 0.1, 0.25, 0.5],
    });

    for (const item of this.navItems) {
      const section = document.getElementById(item.fragment);
      if (section) this.sectionObserver.observe(section);
    }
  }

  private updateScrolledState(): void {
    this.isScrolled.set(window.scrollY > 40);
  }

  private setMobileMenu(isOpen: boolean, restoreFocus = false): void {
    const wasOpen = this.mobileMenuOpen();
    this.mobileMenuOpen.set(isOpen);
    document.body.classList.toggle('menu-open', isOpen);

    if (isOpen) {
      requestAnimationFrame(() => this.getMenuFocusableElements()[0]?.focus());
    } else if (restoreFocus && wasOpen) {
      requestAnimationFrame(() => this.menuToggle().nativeElement.focus());
    }
  }

  private getMenuFocusableElements(): HTMLElement[] {
    return Array.from(
      this.mainNavigation().nativeElement.querySelectorAll<HTMLElement>(
        'a[href], button:not([disabled]), [tabindex="0"]',
      ),
    ).filter((element) => element.getAttribute('aria-hidden') !== 'true');
  }

  private updateActiveSectionFromPosition(): void {
    const marker = this.navbar.offsetHeight + 40;
    let currentSection = this.navItems[0].fragment;

    for (const item of this.navItems) {
      const section = document.getElementById(item.fragment);
      if (section && section.getBoundingClientRect().top <= marker) {
        currentSection = item.fragment;
      }
    }

    this.activeSection.set(currentSection);
  }
}
