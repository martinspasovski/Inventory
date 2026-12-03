import { HttpClient, HttpStatusCode } from '@angular/common/http';
import { inject, Injectable, signal } from '@angular/core';
import { API_BASE_URL } from './api-base-url';

const READINESS_TIMEOUT_MS = 5000;

@Injectable({ providedIn: 'root' })
export class ApiReadiness {
  private readonly http = inject(HttpClient);
  private readonly url = `${inject(API_BASE_URL)}/health/database`;
  private readonly unavailable = signal(false);
  private readonly checking = signal(false);

  readonly isUnavailable = this.unavailable.asReadonly();
  readonly isChecking = this.checking.asReadonly();

  check(): void {
    if (this.checking()) {
      return;
    }

    this.checking.set(true);
    this.http.get(this.url, { observe: 'response', timeout: READINESS_TIMEOUT_MS }).subscribe({
      next: (response) => this.complete(response.status === HttpStatusCode.Ok),
      error: () => this.complete(false),
    });
  }

  private complete(available: boolean): void {
    this.unavailable.set(!available);
    this.checking.set(false);
  }
}
