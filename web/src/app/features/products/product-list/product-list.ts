import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { FormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatPaginatorModule, PageEvent } from '@angular/material/paginator';
import { MatSelectModule } from '@angular/material/select';
import { MatTableModule } from '@angular/material/table';
import { ActivatedRoute, ParamMap, Router, RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  catchError,
  combineLatest,
  distinctUntilChanged,
  map,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import { readApiProblem } from '../../../core/http/problem-details';
import { CategoriesApi } from '../../categories/data-access/categories-api';
import type { Category } from '../../categories/data-access/categories-api';
import type { ProductPage } from '../data-access/product-contracts';
import { ProductsApi } from '../data-access/products-api';

const FIRST_PAGE = 1;
const PAGE_SIZE = 20;
const MAX_API_INTEGER = 2_147_483_647;

interface GridQuery {
  search: string;
  categoryId: number | null;
  page: number;
}

type GridState =
  | { status: 'loading' }
  | { status: 'ready'; result: ProductPage }
  | { status: 'error'; message: string };

interface CategoryState {
  items: Category[];
  error: string | null;
}

const LOADING: GridState = { status: 'loading' };

@Component({
  imports: [
    DecimalPipe,
    FormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatPaginatorModule,
    MatSelectModule,
    MatTableModule,
  ],
  templateUrl: './product-list.html',
  styleUrl: './product-list.scss',
})
export class ProductList {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly products = inject(ProductsApi);
  private readonly categoriesApi = inject(CategoriesApi);
  private readonly reloadProducts = new BehaviorSubject<void>(undefined);
  private readonly reloadCategories = new BehaviorSubject<void>(undefined);
  private readonly queryChanges = this.route.queryParamMap.pipe(
    map(readQuery),
    distinctUntilChanged(
      (previous, current) =>
        previous.search === current.search &&
        previous.categoryId === current.categoryId &&
        previous.page === current.page,
    ),
  );

  protected readonly columns = ['product', 'sku', 'categories', 'price', 'stock'];
  protected readonly pageSize = PAGE_SIZE;
  protected readonly matchingCount = signal(0);
  protected readonly query = toSignal(this.queryChanges, {
    initialValue: readQuery(this.route.snapshot.queryParamMap),
  });
  protected readonly categories = toSignal(
    this.reloadCategories.pipe(
      switchMap(() =>
        this.categoriesApi.list().pipe(
          map((items): CategoryState => ({ items, error: null })),
          catchError((error: unknown) =>
            of({
              items: [],
              error: readApiProblem(error, 'Categories could not be loaded.').message,
            }),
          ),
          startWith({ items: [], error: null }),
        ),
      ),
    ),
    { initialValue: { items: [], error: null } },
  );
  protected readonly grid = toSignal(
    combineLatest([this.queryChanges, this.reloadProducts]).pipe(
      switchMap(([query]) =>
        this.products
          .list({
            search: query.search || undefined,
            categoryId: query.categoryId ?? undefined,
            page: query.page,
            pageSize: PAGE_SIZE,
          })
          .pipe(
            map((result): GridState => this.showPage(query, result)),
            catchError((error: unknown) =>
              of<GridState>({
                status: 'error',
                message: readApiProblem(error, 'Inventory could not be loaded.').message,
              }),
            ),
            startWith(LOADING),
          ),
      ),
    ),
    { initialValue: LOADING },
  );

  protected search(value: string): void {
    this.navigate({ ...this.query(), search: value.trim(), page: FIRST_PAGE });
  }

  protected selectCategory(value: number | ''): void {
    this.navigate({ ...this.query(), categoryId: value === '' ? null : value, page: FIRST_PAGE });
  }

  protected changePage(event: PageEvent): void {
    this.navigate({ ...this.query(), page: event.pageIndex + FIRST_PAGE });
  }

  protected retryProducts(): void {
    this.reloadProducts.next();
  }

  protected retryCategories(): void {
    this.reloadCategories.next();
  }

  private showPage(query: GridQuery, result: ProductPage): GridState {
    const lastPage = Math.max(FIRST_PAGE, Math.ceil(result.totalCount / PAGE_SIZE));
    if (query.page > lastPage && result.items.length === 0) {
      this.navigate({ ...query, page: lastPage }, true);
      return LOADING;
    }

    this.matchingCount.set(result.totalCount);
    return { status: 'ready', result };
  }

  private navigate(query: GridQuery, replaceUrl = false): void {
    void this.router.navigate([], {
      relativeTo: this.route,
      queryParams: {
        search: query.search || null,
        categoryId: query.categoryId,
        page: query.page === FIRST_PAGE ? null : query.page,
      },
      replaceUrl,
    });
  }
}

function readQuery(params: ParamMap): GridQuery {
  return {
    search: params.get('search')?.trim() ?? '',
    categoryId: positiveInteger(params.get('categoryId')),
    page: positiveInteger(params.get('page')) ?? FIRST_PAGE,
  };
}

function positiveInteger(value: string | null): number | null {
  if (!value || !/^\d+$/.test(value)) {
    return null;
  }

  const number = Number(value);
  return number > 0 && number <= MAX_API_INTEGER ? number : null;
}
