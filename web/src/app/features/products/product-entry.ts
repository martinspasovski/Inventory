import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { ActivatedRoute, RouterLink } from '@angular/router';

@Component({
  imports: [MatButtonModule, RouterLink],
  template: `
    <a matButton routerLink="/products" queryParamsHandling="preserve">Back to inventory</a>
    <h1>{{ heading }}</h1>
    <p>{{ message }}</p>
  `,
})
export class ProductEntry {
  private readonly route = inject(ActivatedRoute);
  protected readonly heading = this.route.snapshot.data['heading'];
  protected readonly message = this.route.snapshot.data['message'];
}
