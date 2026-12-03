import { Component, inject } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { ApiReadiness } from './core/http/api-readiness';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet, MatButtonModule],
  selector: 'app-root',
  template: `
    <a class="skip-link" href="#content">Skip to content</a>
    <header class="workspace-header">
      <nav aria-label="Workspace">
        <a routerLink="/products" routerLinkActive="active" ariaCurrentWhenActive="page">
          Inventory
        </a>
        <a routerLink="/categories" routerLinkActive="active" ariaCurrentWhenActive="page">
          Categories
        </a>
      </nav>
    </header>
    <main id="content" tabindex="-1">
      @if (apiReadiness.isUnavailable()) {
        <div class="api-notice">
          <span role="alert">The Inventory API is unavailable.</span>
          <button
            matButton
            type="button"
            [disabled]="apiReadiness.isChecking()"
            (click)="apiReadiness.check()"
          >
            {{ apiReadiness.isChecking() ? 'Checking…' : 'Check again' }}
          </button>
        </div>
      }
      <router-outlet />
    </main>
  `,
  styles: `
    .api-notice {
      display: flex;
      flex-wrap: wrap;
      align-items: center;
      gap: 0.5rem;
      margin-block-end: 1rem;
      padding: 0.5rem 1rem;
      border-radius: 0.5rem;
      background: var(--mat-sys-error-container);
      color: var(--mat-sys-on-error-container);
    }
  `,
})
export class App {
  protected readonly apiReadiness = inject(ApiReadiness);

  constructor() {
    this.apiReadiness.check();
  }
}
