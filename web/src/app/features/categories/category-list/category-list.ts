import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { readApiProblem } from '../../../core/http/problem-details';
import { CategoryForm } from '../category-form/category-form';
import { CategoriesApi } from '../data-access/categories-api';
import type { Category } from '../data-access/categories-api';

type CategoryListState =
  | { status: 'loading' }
  | { status: 'ready'; items: Category[] }
  | { status: 'error'; message: string };

@Component({
  imports: [MatButtonModule],
  templateUrl: './category-list.html',
  styleUrl: './category-list.scss',
})
export class CategoryList {
  private readonly api = inject(CategoriesApi);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);
  protected readonly state = signal<CategoryListState>({ status: 'loading' });

  constructor() {
    this.load();
  }

  protected load(): void {
    this.state.set({ status: 'loading' });
    this.api
      .list()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe({
        next: (items) => this.state.set({ status: 'ready', items }),
        error: (error: unknown) =>
          this.state.set({
            status: 'error',
            message: readApiProblem(error, 'Categories could not be loaded.').message,
          }),
      });
  }

  protected edit(category: Category | null): void {
    this.dialog
      .open<CategoryForm, Category | null, Category>(CategoryForm, { data: category })
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((saved) => {
        if (!saved) {
          return;
        }

        this.state.update((state) => {
          if (state.status !== 'ready') {
            return state;
          }

          const items = [...state.items.filter((item) => item.id !== saved.id), saved];
          items.sort((left, right) => left.name.localeCompare(right.name, 'en'));
          return { status: 'ready', items };
        });
      });
  }
}
