import { Component } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { Subject, of } from 'rxjs';

import { ActionState } from './action-state';
import { LoadState } from './load-state';

@Component({ template: '' })
class OwnerComponent {
  readonly load = new LoadState();
  readonly action = new ActionState<number>();
  readonly lastingAction = new ActionState<number>({ outlivesOwner: true });
}

describe('request state', () => {
  function createOwner() {
    const fixture = TestBed.createComponent(OwnerComponent);
    return { fixture, owner: fixture.componentInstance };
  }

  describe('LoadState', () => {
    it('clears the previous error on retry and stops loading once the data is stored', () => {
      const { owner } = createOwner();
      const failing = new Subject<string>();
      owner.load.run(failing, () => undefined);
      failing.error(new Error('offline'));
      expect(owner.load.isLoading()).toBe(false);
      expect(owner.load.errorMessage()).toBe('offline');

      const request = new Subject<string>();
      const loaded: string[] = [];
      owner.load.run(request, (value) => loaded.push(value));
      expect(owner.load.isLoading()).toBe(true);
      expect(owner.load.errorMessage()).toBe('');

      request.next('data');
      expect(loaded).toEqual(['data']);
      expect(owner.load.isLoading()).toBe(false);
    });

    it('keeps the content on screen during a silent reload', () => {
      const { owner } = createOwner();
      owner.load.run(of('first'), () => undefined);
      const request = new Subject<string>();

      owner.load.run(request, () => undefined, { silent: true });
      expect(owner.load.isLoading()).toBe(false);

      request.error(new Error('offline'));
      expect(owner.load.errorMessage()).toBe('offline');
    });

    it('stops with its owner', () => {
      const { fixture, owner } = createOwner();
      const request = new Subject<string>();
      owner.load.run(request, () => undefined);

      fixture.destroy();

      expect(request.observed).toBe(false);
    });
  });

  describe('ActionState', () => {
    it('tracks each item separately until its own request ends', () => {
      const { owner } = createOwner();
      const first = new Subject<string>();
      const second = new Subject<string>();
      const results: string[] = [];
      const handlers = {
        success: (value: string) => results.push(value),
        failure: (error: { message: string }) => results.push(error.message),
      };
      owner.action.run(1, first, handlers);
      owner.action.run(2, second, handlers);

      first.next('saved');
      expect(owner.action.isPendingFor(1)).toBe(false);
      expect(owner.action.isPendingFor(2)).toBe(true);

      second.error(new Error('failed'));
      expect(owner.action.isPending()).toBe(false);
      expect(results).toEqual(['saved', 'failed']);
    });

    it('cancels with its owner unless it must outlive it', () => {
      const { fixture, owner } = createOwner();
      const cancelled = new Subject<string>();
      const lasting = new Subject<string>();
      const handlers = { success: vi.fn(), failure: vi.fn() };
      owner.action.run(1, cancelled, handlers);
      owner.lastingAction.run(1, lasting, handlers);

      fixture.destroy();
      expect(cancelled.observed).toBe(false);
      expect(lasting.observed).toBe(true);

      lasting.next('saved');
      expect(handlers.success).toHaveBeenCalledOnce();
    });
  });
});
