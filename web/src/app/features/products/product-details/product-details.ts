import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed, toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  catchError,
  combineLatest,
  distinctUntilChanged,
  map,
  of,
  startWith,
  switchMap,
  tap,
} from 'rxjs';
import type {
  ProductDetails as ProductDetailsModel,
  Translation,
} from '../data-access/product-contracts';
import { ProductsApi } from '../data-access/products-api';
import { readApiProblem } from '../../../core/http/problem-details';
import { Notifications } from '../../../core/notifications';
import { DeleteProductDialog } from './delete-product-dialog';
import type { DeleteProductDialogData } from './delete-product-dialog';

const ENGLISH = 'en';
const MAX_PRODUCT_ID = 2_147_483_647;
const ETAG_HEADER = 'ETag';

type DetailsState =
  | { status: 'loading' }
  | { status: 'missing' }
  | { status: 'error'; message: string }
  | {
      status: 'ready';
      product: ProductDetailsModel;
      translation: Translation | undefined;
      etag: string | null;
    };

type DeleteState =
  { status: 'idle' | 'confirming' | 'deleting' } | { status: 'error' | 'stale'; message: string };

const DELETE_IDLE: DeleteState = { status: 'idle' };

const LOADING: DetailsState = { status: 'loading' };
const MISSING: DetailsState = { status: 'missing' };

@Component({
  imports: [DecimalPipe, MatButtonModule, RouterLink],
  templateUrl: './product-details.html',
  styleUrl: './product-details.scss',
})
export class ProductDetails {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly products = inject(ProductsApi);
  private readonly dialog = inject(MatDialog);
  private readonly notifications = inject(Notifications);
  private readonly destroyRef = inject(DestroyRef);
  private readonly reload = new BehaviorSubject<void>(undefined);
  protected readonly deletion = signal<DeleteState>(DELETE_IDLE);
  private readonly productId = this.route.paramMap.pipe(
    map((params) => parseProductId(params.get('id'))),
    distinctUntilChanged(),
    tap(() => this.deletion.set(DELETE_IDLE)),
  );

  protected readonly state = toSignal(
    combineLatest([this.productId, this.reload]).pipe(
      switchMap(([id]) => {
        if (id === null) {
          return of(MISSING);
        }

        return this.products.details(id, ENGLISH).pipe(
          map(({ body, headers }): DetailsState => {
            if (!body) {
              return MISSING;
            }

            return {
              status: 'ready',
              etag: headers.get(ETAG_HEADER),
              product: {
                ...body,
                gallery: [...body.gallery].sort((left, right) => left.id - right.id),
              },
              translation: body.translations.find(
                (translation) => translation.languageCode === ENGLISH,
              ),
            };
          }),
          catchError((error: unknown) => {
            if (error instanceof HttpErrorResponse && error.status === HttpStatusCode.NotFound) {
              return of(MISSING);
            }

            return of<DetailsState>({
              status: 'error',
              message: readApiProblem(error, 'Product details could not be loaded.').message,
            });
          }),
          startWith(LOADING),
        );
      }),
    ),
    { initialValue: LOADING },
  );

  protected retry(): void {
    this.deletion.set(DELETE_IDLE);
    this.reload.next();
  }

  protected confirmDelete(): void {
    const details = this.state();
    const deletion = this.deletion();
    if (
      details.status !== 'ready' ||
      !details.etag ||
      (deletion.status !== 'idle' && deletion.status !== 'error')
    ) {
      return;
    }

    const etag = details.etag;
    this.deletion.set({ status: 'confirming' });
    this.dialog
      .open<DeleteProductDialog, DeleteProductDialogData, boolean>(DeleteProductDialog, {
        data: { name: details.translation?.name || details.product.sku, sku: details.product.sku },
      })
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((confirmed) => {
        if (this.state() !== details) {
          return;
        }
        if (!confirmed) {
          this.deletion.set(deletion);
          return;
        }

        this.deletion.set({ status: 'deleting' });
        this.products
          .delete(details.product.id, etag)
          .pipe(takeUntilDestroyed(this.destroyRef))
          .subscribe({
            next: () => {
              if (this.state() === details) {
                this.notifications.confirm('Product deleted');
                void this.router.navigate(['/products'], { queryParamsHandling: 'preserve' });
              }
            },
            error: (error: unknown) => {
              if (this.state() === details) {
                this.deletion.set(readDeleteError(error));
              }
            },
          });
      });
  }
}

function readDeleteError(error: unknown): DeleteState {
  if (error instanceof HttpErrorResponse && error.status === HttpStatusCode.PreconditionFailed) {
    return {
      status: 'stale',
      message: 'This product changed. Reload the latest version before deleting it.',
    };
  }
  if (error instanceof HttpErrorResponse && error.status === HttpStatusCode.NotFound) {
    return {
      status: 'stale',
      message: 'This product is no longer available. Reload product details.',
    };
  }
  const problem = readApiProblem(error, 'The product could not be deleted.');
  return { status: 'error', message: `${problem.message} Try deleting the product again.` };
}

function parseProductId(value: string | null): number | null {
  if (!value || !/^\d+$/.test(value)) {
    return null;
  }

  const id = Number(value);
  return id > 0 && id <= MAX_PRODUCT_ID ? id : null;
}
