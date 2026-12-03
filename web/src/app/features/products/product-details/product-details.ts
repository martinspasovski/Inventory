import { DecimalPipe } from '@angular/common';
import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, inject } from '@angular/core';
import { toSignal } from '@angular/core/rxjs-interop';
import { MatButtonModule } from '@angular/material/button';
import { ActivatedRoute, RouterLink } from '@angular/router';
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
import type {
  ProductDetails as ProductDetailsModel,
  Translation,
} from '../data-access/product-contracts';
import { ProductsApi } from '../data-access/products-api';
import { readApiProblem } from '../../../core/http/problem-details';

const ENGLISH = 'en';
const MAX_PRODUCT_ID = 2_147_483_647;

type DetailsState =
  | { status: 'loading' }
  | { status: 'missing' }
  | { status: 'error'; message: string }
  | { status: 'ready'; product: ProductDetailsModel; translation: Translation | undefined };

const LOADING: DetailsState = { status: 'loading' };
const MISSING: DetailsState = { status: 'missing' };

@Component({
  imports: [DecimalPipe, MatButtonModule, RouterLink],
  templateUrl: './product-details.html',
  styleUrl: './product-details.scss',
})
export class ProductDetails {
  private readonly route = inject(ActivatedRoute);
  private readonly products = inject(ProductsApi);
  private readonly reload = new BehaviorSubject<void>(undefined);
  private readonly productId = this.route.paramMap.pipe(
    map((params) => parseProductId(params.get('id'))),
    distinctUntilChanged(),
  );

  protected readonly state = toSignal(
    combineLatest([this.productId, this.reload]).pipe(
      switchMap(([id]) => {
        if (id === null) {
          return of(MISSING);
        }

        return this.products.details(id, ENGLISH).pipe(
          map(({ body }): DetailsState => {
            if (!body) {
              return MISSING;
            }

            return {
              status: 'ready',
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
    this.reload.next();
  }
}

function parseProductId(value: string | null): number | null {
  if (!value || !/^\d+$/.test(value)) {
    return null;
  }

  const id = Number(value);
  return id > 0 && id <= MAX_PRODUCT_ID ? id : null;
}
