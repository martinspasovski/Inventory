import { HttpEventType } from '@angular/common/http';
import { computed, inject, Injectable, signal } from '@angular/core';
import { catchError, concatMap, endWith, finalize, from, ignoreElements, map, of, tap } from 'rxjs';
import { readApiProblem } from '../../../../core/http/problem-details';
import type { ProductImage } from '../../data-access/product-contracts';
import { ProductImagesApi } from '../../data-access/product-images-api';

type UploadStatus = 'pending' | 'uploading' | 'succeeded' | 'failed';

interface QueuedImage {
  id: number;
  file: File;
  status: UploadStatus;
  progress?: number;
  error?: string;
  imageId?: number;
}

@Injectable()
export class EditorGallery {
  private readonly api = inject(ProductImagesApi);
  private nextId = 0;
  private readonly queued = signal<QueuedImage[]>([]);
  private readonly images = signal<ProductImage[]>([]);
  private readonly uploading = signal(false);
  private readonly deleting = signal<number | null>(null);
  private readonly deletionError = signal('');

  readonly queue = this.queued.asReadonly();
  readonly attached = this.images.asReadonly();
  readonly deletingId = this.deleting.asReadonly();
  readonly deleteError = this.deletionError.asReadonly();
  readonly busy = computed(() => this.uploading() || this.deleting() !== null);
  readonly hasPending = computed(() => this.queue().some((item) => item.status !== 'succeeded'));
  readonly hasFailed = computed(() => this.queue().some((item) => item.status === 'failed'));

  resetQueue(): void {
    this.queued.set([]);
    this.deletionError.set('');
  }

  showImages(images: readonly ProductImage[]): void {
    this.images.set([...images].sort((left, right) => left.id - right.id));
  }

  add(files: FileList): void {
    this.queued.update((items) => [
      ...items,
      ...Array.from(files, (file): QueuedImage => ({
        id: ++this.nextId,
        file,
        status: 'pending',
      })),
    ]);
  }

  remove(id: number): void {
    this.queued.update((items) => items.filter((item) => item.id !== id));
  }

  upload(productId: number, onlyId?: number) {
    const items = this.queue().filter(
      (item) => item.status !== 'succeeded' && (onlyId === undefined || item.id === onlyId),
    );
    if (!items.length) {
      return of(undefined);
    }

    this.uploading.set(true);
    return from(items).pipe(
      concatMap((item) => this.uploadFile(productId, item)),
      ignoreElements(),
      tap({ complete: () => this.uploading.set(false) }),
      endWith(undefined),
      finalize(() => this.uploading.set(false)),
    );
  }

  delete(productId: number, imageId: number) {
    this.deleting.set(imageId);
    this.deletionError.set('');
    return this.api.delete(productId, imageId).pipe(
      tap(() => {
        this.images.update((images) => images.filter((image) => image.id !== imageId));
        this.queued.update((items) => items.filter((item) => item.imageId !== imageId));
      }),
      catchError((error: unknown) => {
        this.deletionError.set(readApiProblem(error, 'The image could not be deleted.').message);
        return of(undefined);
      }),
      finalize(() => this.deleting.set(null)),
    );
  }

  private uploadFile(productId: number, item: QueuedImage) {
    this.update(item.id, { status: 'uploading', progress: undefined, error: undefined });
    return this.api.upload(productId, item.file).pipe(
      map((event) => {
        if (event.type === HttpEventType.UploadProgress && event.total) {
          this.update(item.id, { progress: Math.round((event.loaded / event.total) * 100) });
        }

        if (event.type === HttpEventType.Response) {
          if (!event.body) {
            this.update(item.id, {
              status: 'failed',
              error: 'The upload response did not include an image.',
            });
            return;
          }
          this.showImages([...this.attached(), event.body]);
          this.update(item.id, { status: 'succeeded', imageId: event.body.id });
        }
      }),
      catchError((error: unknown) => {
        this.update(item.id, {
          status: 'failed',
          error: readApiProblem(error, 'The image could not be uploaded.').message,
        });
        return of(undefined);
      }),
    );
  }

  private update(id: number, patch: Partial<QueuedImage>): void {
    this.queued.update((items) =>
      items.map((item) => (item.id === id ? { ...item, ...patch } : item)),
    );
  }
}
