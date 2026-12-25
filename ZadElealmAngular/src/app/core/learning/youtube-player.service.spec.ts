import { TestBed } from '@angular/core/testing';

import { YoutubePlayerService, extractYoutubeVideoId } from './youtube-player.service';

describe('YoutubePlayerService', () => {
  it('asks YouTube again after a failed load', async () => {
    const service = TestBed.inject(YoutubePlayerService);
    const events = { onReady: vi.fn(), onStateChange: vi.fn(), onError: vi.fn() };
    const script = () => document.getElementById('youtube-iframe-api');

    for (let attempt = 0; attempt < 2; attempt++) {
      const player = service.createPlayer(document.createElement('div'), 'abc123xyz', events);
      expect(script()).not.toBeNull();
      script()!.dispatchEvent(new Event('error'));
      await expect(player).rejects.toThrow();
      expect(script()).toBeNull();
    }
  });
});

describe('extractYoutubeVideoId', () => {
  it('supports watch, short, embed, and direct YouTube identifiers', () => {
    expect(extractYoutubeVideoId('https://www.youtube.com/watch?v=abc123xyz')).toBe('abc123xyz');
    expect(extractYoutubeVideoId('https://youtu.be/abc123xyz')).toBe('abc123xyz');
    expect(extractYoutubeVideoId('https://www.youtube.com/embed/abc123xyz')).toBe('abc123xyz');
    expect(extractYoutubeVideoId('abc123xyz')).toBe('abc123xyz');
  });
});
