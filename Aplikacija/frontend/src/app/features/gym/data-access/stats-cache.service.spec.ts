import { TestBed } from '@angular/core/testing';

import { StatsCache } from './stats-cache.service';

describe('StatsCache', () => {
  let service: StatsCache;

  beforeEach(() => {
    TestBed.configureTestingModule({});
    service = TestBed.inject(StatsCache);
  });

  it('should be created', () => {
    expect(service).toBeTruthy();
  });
});
