import { InjectionToken } from '@angular/core';

export const API_BASE_URL = new InjectionToken<string>('Inventory API base URL', {
  providedIn: 'root',
  factory: () => '/api',
});

export function resolveApiUrl(baseUrl: string, url: string): string {
  return url.startsWith('/') ? `${baseUrl}${url}` : url;
}
