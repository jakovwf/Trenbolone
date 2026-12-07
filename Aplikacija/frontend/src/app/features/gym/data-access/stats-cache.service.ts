import { Injectable } from '@angular/core';

export type CacheablePeriod = 'week' | 'month' | 'sixMonths' | 'year';

const TTL_MS  = 60_000;
const PREFIX  = 'gym_stats_';

interface CacheEntry<T> {
  data:      T;
  savedAt:   number;
  dateKey:   string;
}

@Injectable({ providedIn: 'root' })
export class StatsCache {

  get<T>(period: CacheablePeriod): T | null {
    try {
      const raw = localStorage.getItem(PREFIX + period);
      if (!raw) return null;

      const entry = JSON.parse(raw) as CacheEntry<T>;
      const today = new Date().toISOString().slice(0, 10);

      const expired  = (Date.now() - entry.savedAt) > TTL_MS;
      const staleDay = entry.dateKey !== today;

      if (expired || staleDay) {
        localStorage.removeItem(PREFIX + period);
        return null;
      }

      return entry.data;
    } catch {
      return null;
    }
  }

  set<T>(period: CacheablePeriod, data: T): void {
    const entry: CacheEntry<T> = {
      data,
      savedAt: Date.now(),
      dateKey: new Date().toISOString().slice(0, 10),
    };
    try {
      localStorage.setItem(PREFIX + period, JSON.stringify(entry));
    } catch {}
  }

  bust(period: CacheablePeriod): void {
    localStorage.removeItem(PREFIX + period);
  }

  bustAll(): void {
    Object.keys(localStorage)
      .filter(k => k.startsWith(PREFIX))
      .forEach(k => localStorage.removeItem(k));
  }
}
