import { Component } from '@angular/core';
import { RouterLink, RouterLinkActive, RouterOutlet } from '@angular/router';

@Component({
  imports: [RouterLink, RouterLinkActive, RouterOutlet],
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
      <router-outlet />
    </main>
  `,
})
export class App {}
