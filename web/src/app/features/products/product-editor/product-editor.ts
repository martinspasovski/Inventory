import { HttpErrorResponse, HttpStatusCode } from '@angular/common/http';
import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { AbstractControl, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MatDialog } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import {
  BehaviorSubject,
  catchError,
  combineLatest,
  distinctUntilChanged,
  forkJoin,
  map,
  of,
  startWith,
  switchMap,
} from 'rxjs';
import type { Observable } from 'rxjs';
import { readApiProblem } from '../../../core/http/problem-details';
import { Notifications } from '../../../core/notifications';
import { CategoryForm } from '../../categories/category-form/category-form';
import { CategoriesApi } from '../../categories/data-access/categories-api';
import type { Category } from '../../categories/data-access/categories-api';
import type { ProductDetails, ProductInput, Translation } from '../data-access/product-contracts';
import { ProductsApi } from '../data-access/products-api';
import { DiscardProductChanges } from './discard-product-changes';
import {
  EDIT_LIMITS,
  ENGLISH,
  LANGUAGES,
  makeProductForm,
  PRICE_STEP,
  translationRow,
} from './product-editor-form';

const ETAG_HEADER = 'ETag';
const MAX_PRODUCT_ID = 2_147_483_647;

type EditorLoad =
  | { status: 'loading' }
  | { status: 'error'; message: string; retry: boolean }
  | {
      status: 'ready';
      id: number | null;
      categories: Category[];
      product: ProductDetails | null;
      etag: string | null;
    };

@Component({
  imports: [
    ReactiveFormsModule,
    RouterLink,
    MatButtonModule,
    MatFormFieldModule,
    MatInputModule,
    MatSelectModule,
  ],
  templateUrl: './product-editor.html',
  styleUrl: './product-editor.scss',
  host: { '(window:beforeunload)': 'warnBeforeUnload($event)' },
})
export class ProductEditor {
  private readonly route = inject(ActivatedRoute);
  private readonly router = inject(Router);
  private readonly products = inject(ProductsApi);
  private readonly categories = inject(CategoriesApi);
  private readonly notifications = inject(Notifications);
  private readonly dialog = inject(MatDialog);
  private readonly destroyRef = inject(DestroyRef);
  private readonly reloadRequests = new BehaviorSubject<void>(undefined);
  private readonly apiErrors = signal<Record<string, string[]>>({});

  protected readonly form = makeProductForm();
  protected readonly rows = this.form.controls.translations;
  protected readonly limits = EDIT_LIMITS;
  protected readonly priceStep = PRICE_STEP;
  protected readonly state = signal<EditorLoad>({ status: 'loading' });
  protected readonly saving = signal(false);
  protected readonly saveError = signal('');
  protected readonly stale = signal(false);

  constructor() {
    const ids = this.route.paramMap.pipe(
      map((params) => params.get('id')),
      distinctUntilChanged(),
    );
    combineLatest([ids, this.reloadRequests])
      .pipe(
        switchMap(([id]) => this.load(id)),
        takeUntilDestroyed(),
      )
      .subscribe((state) => {
        if (state.status === 'ready') {
          this.resetForm(state.product);
        }
        this.state.set(state);
      });
  }

  canLeave() {
    if (this.saving()) {
      return false;
    }
    return this.form.dirty ? this.confirmDiscard() : true;
  }

  protected warnBeforeUnload(event: BeforeUnloadEvent): void {
    if (this.form.dirty || this.saving()) {
      event.preventDefault();
      event.returnValue = true;
    }
  }

  protected languageLabel(code: string): string {
    return LANGUAGES.find((language) => language.code === code)?.label ?? code;
  }

  protected availableLanguages() {
    const used = this.rows.controls.map((row) => row.controls.languageCode.value);
    return LANGUAGES.filter((language) => !used.includes(language.code));
  }

  protected addLanguage(code: string): void {
    if (!this.availableLanguages().some((language) => language.code === code)) {
      return;
    }
    this.rows.push(translationRow({ languageCode: code, name: '', description: null }));
    this.form.markAsDirty();
  }

  protected removeLanguage(index: number): void {
    if (this.rows.at(index).controls.languageCode.value === ENGLISH) {
      return;
    }
    this.rows.removeAt(index);
    this.form.markAsDirty();
    this.apiErrors.update((errors) =>
      Object.fromEntries(
        Object.entries(errors).filter(
          ([key]) => !key.replace(/^\$\./, '').toLowerCase().startsWith('translations'),
        ),
      ),
    );
  }

  protected isEnglish(code: string): boolean {
    return code === ENGLISH;
  }

  protected createCategory(): void {
    const current = this.state();
    if (current.status !== 'ready' || this.saving()) {
      return;
    }

    this.dialog
      .open<CategoryForm, null, Category>(CategoryForm, { data: null })
      .afterClosed()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((category) => {
        if (!category || this.state() !== current) {
          return;
        }

        const selection = this.form.controls.categoryIds;
        selection.setValue([...selection.value, category.id]);
        selection.markAsDirty();
        const categories = [...current.categories, category].sort((left, right) =>
          left.name.localeCompare(right.name, 'en'),
        );
        this.state.set({ ...current, categories });
      });
  }

  protected reload(): void {
    if (!this.form.dirty) {
      this.reloadRequests.next();
      return;
    }

    this.confirmDiscard()
      .pipe(takeUntilDestroyed(this.destroyRef))
      .subscribe((confirmed) => {
        if (confirmed) {
          this.form.markAsPristine();
          this.reloadRequests.next();
        }
      });
  }

  protected fieldMessage(path: string, control?: AbstractControl): string {
    const messages = Object.entries(this.apiErrors())
      .filter(([key]) => {
        const field = key.replace(/^\$\./, '').toLowerCase();
        return (
          field === path.toLowerCase() ||
          (field.startsWith(path.toLowerCase() + '[') && path === 'categoryIds')
        );
      })
      .flatMap(([, errors]) => errors);
    if (messages.length) {
      return messages.join(' ');
    }
    if (!control?.touched || !control.errors) {
      return '';
    }
    if (control.hasError('required')) return 'This field is required.';
    if (control.hasError('maxlength'))
      return `Use at most ${control.errors['maxlength'].requiredLength} characters.`;
    if (control.hasError('skuFormat')) return 'Use letters, digits, hyphens, or underscores.';
    if (control.hasError('priceFormat'))
      return 'Enter a nonnegative price with up to two decimal places.';
    return `Enter a whole number between 0 and ${EDIT_LIMITS.stock.toLocaleString('en')}.`;
  }

  protected save(): void {
    const loaded = this.state();
    if (loaded.status !== 'ready' || this.saving() || this.stale()) {
      return;
    }

    this.form.markAllAsTouched();
    if (this.form.invalid) {
      return;
    }

    const { sku, price, quantityInStock, categoryIds, translations } = this.form.getRawValue();
    if (price === null || quantityInStock === null) {
      return;
    }

    const input: ProductInput = {
      price,
      quantityInStock,
      categoryIds,
      translations: translations.map(({ languageCode, name, description }) => ({
        languageCode,
        name: name.trim(),
        description: description || null,
      })),
    };
    const create = loaded.id === null;
    const request: Observable<unknown> =
      loaded.id === null
        ? this.products.create({ ...input, sku: sku.trim() })
        : this.products.update(loaded.id, input, loaded.etag!);

    this.apiErrors.set({});
    this.saveError.set('');
    this.saving.set(true);
    request.pipe(takeUntilDestroyed(this.destroyRef)).subscribe({
      next: () => {
        this.form.markAsPristine();
        this.saving.set(false);
        this.notifications.confirm(create ? 'Product created' : 'Product saved');
        if (create) {
          const { search, categoryId } = this.route.snapshot.queryParams;
          void this.router.navigate(['/products'], { queryParams: { search, categoryId } });
        } else {
          void this.router.navigate(['/products', loaded.id], { queryParamsHandling: 'preserve' });
        }
      },
      error: (error: unknown) => {
        this.saving.set(false);
        if (
          error instanceof HttpErrorResponse &&
          error.status === HttpStatusCode.PreconditionFailed
        ) {
          this.stale.set(true);
          this.saveError.set(
            'This product changed after you opened it. Reload the latest version to continue.',
          );
          return;
        }
        const problem = readApiProblem(error, 'The product could not be saved.');
        this.apiErrors.set(problem.fieldErrors);
        this.saveError.set(problem.message);
      },
    });
  }

  private confirmDiscard() {
    return this.dialog
      .open(DiscardProductChanges)
      .afterClosed()
      .pipe(map((result) => result === true));
  }

  private load(rawId: string | null) {
    const id = rawId === null ? null : Number(rawId);
    if (rawId !== null && (!/^\d+$/.test(rawId) || id === null || id < 1 || id > MAX_PRODUCT_ID)) {
      return of<EditorLoad>({ status: 'error', message: 'Product not found.', retry: false });
    }

    return forkJoin({
      categories: this.categories.list(),
      response: id === null ? of(null) : this.products.details(id, ENGLISH),
    }).pipe(
      map(({ categories, response }): EditorLoad => {
        const product = response?.body ?? null;
        const etag = response?.headers.get(ETAG_HEADER) ?? null;
        if (id !== null && (!product || !etag)) {
          return {
            status: 'error',
            message: 'The product could not be loaded for editing.',
            retry: true,
          };
        }
        return { status: 'ready', id, categories, product, etag };
      }),
      catchError((error: unknown) => {
        const missing =
          error instanceof HttpErrorResponse && error.status === HttpStatusCode.NotFound;
        return of<EditorLoad>({
          status: 'error',
          message: missing
            ? 'Product not found.'
            : readApiProblem(error, 'The product form could not be loaded.').message,
          retry: !missing,
        });
      }),
      startWith<EditorLoad>({ status: 'loading' }),
    );
  }

  private resetForm(product: ProductDetails | null): void {
    this.rows.clear({ emitEvent: false });
    const translations: Translation[] = product?.translations ?? [
      { languageCode: ENGLISH, name: '', description: null },
    ];
    for (const translation of translations) {
      this.rows.push(translationRow(translation), { emitEvent: false });
    }
    this.form.reset({
      sku: product?.sku ?? '',
      price: product?.price ?? null,
      quantityInStock: product?.quantityInStock ?? null,
      categoryIds: product?.categories.map((category) => category.id) ?? [],
      translations: translations.map((translation) => ({
        ...translation,
        description: translation.description ?? '',
      })),
    });
    this.saveError.set('');
    this.apiErrors.set({});
    this.stale.set(false);
  }
}
