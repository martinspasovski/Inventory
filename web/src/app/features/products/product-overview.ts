import { Component, DestroyRef, inject, OnInit, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { readApiProblem } from '../../core/http/problem-details';
import { ProductsApi } from './data-access/products-api';

type OverviewState =
  { status: 'loading' } | { status: 'ready'; total: number } | { status: 'error'; message: string };

@Component({
  imports: [MatButtonModule],
  template: `
    <h1>Inventory</h1>
    @let overview = state();
    @switch (overview.status) {
      @case ('loading') {
        <p role="status">Loading inventory…</p>
      }
      @case ('ready') {
        <p role="status">
          {{ overview.total }} {{ overview.total === 1 ? 'product' : 'products' }}
        </p>
      }
      @case ('error') {
        <p role="alert">{{ overview.message }}</p>
        <button matButton type="button" (click)="load()">Retry</button>
      }
    }
  `,
})
export class ProductOverview implements OnInit {
  private readonly products = inject(ProductsApi);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly state = signal<OverviewState>({ status: 'loading' });

  ngOnInit(): void {
    this.load();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    this.products
      .list({ pageSize: 1 })
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: ({ totalCount }) => this.state.set({ status: 'ready', total: totalCount }),
        error: (error: unknown) => {
          const problem = readApiProblem(error, 'Inventory could not be loaded.');
          this.state.set({ status: 'error', message: problem.message });
        },
      });
  }
}
