import { Component, DestroyRef, inject, signal } from '@angular/core';
import { takeUntilDestroyed } from '@angular/core/rxjs-interop';
import { FormControl, FormGroup, ReactiveFormsModule } from '@angular/forms';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule, MatDialogRef } from '@angular/material/dialog';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatInputModule } from '@angular/material/input';
import { map } from 'rxjs';
import { readApiProblem } from '../../../core/http/problem-details';
import { Notifications } from '../../../core/notifications';
import { CategoriesApi } from '../data-access/categories-api';
import type { Category } from '../data-access/categories-api';

const MAX_NAME_LENGTH = 200;

@Component({
  imports: [
    ReactiveFormsModule,
    MatButtonModule,
    MatDialogModule,
    MatFormFieldModule,
    MatInputModule,
  ],
  templateUrl: './category-form.html',
  styles: `
    mat-form-field {
      width: 100%;
    }
    .error {
      color: var(--mat-sys-error);
      margin: 0;
    }
  `,
})
export class CategoryForm {
  private readonly api = inject(CategoriesApi);
  private readonly dialog = inject<MatDialogRef<CategoryForm, Category>>(MatDialogRef);
  private readonly notifications = inject(Notifications);
  protected readonly category = inject<Category | null>(MAT_DIALOG_DATA);
  protected readonly name = new FormControl(this.category?.name ?? '', { nonNullable: true });
  private readonly dialogDestroyRef = inject(DestroyRef);
  protected readonly form = new FormGroup({ name: this.name });
  protected readonly saving = signal(false);
  protected readonly errorMessage = signal('');

  constructor() {
    this.name.valueChanges.pipe(takeUntilDestroyed()).subscribe(() => this.errorMessage.set(''));
  }

  protected save(): void {
    if (this.saving()) {
      return;
    }

    const name = this.name.value.trim();
    if (!name || name.length > MAX_NAME_LENGTH) {
      this.errorMessage.set(
        !name ? 'Enter a category name.' : `Use at most ${MAX_NAME_LENGTH} characters.`,
      );
      return;
    }

    const category = this.category;
    const request = category
      ? this.api.rename(category.id, name).pipe(map(() => ({ id: category.id, name })))
      : this.api.create(name);

    this.errorMessage.set('');
    this.saving.set(true);
    this.dialog.disableClose = true;
    request.pipe(takeUntilDestroyed(this.dialogDestroyRef)).subscribe({
      next: (saved) => {
        this.notifications.confirm(category ? 'Category renamed' : 'Category created');
        this.dialog.close(saved);
      },
      error: (error: unknown) => {
        this.saving.set(false);
        this.dialog.disableClose = false;
        const problem = readApiProblem(error, 'The category could not be saved.');
        const nameErrors = Object.entries(problem.fieldErrors).find(
          ([key]) => key.toLowerCase() === 'name' || key.toLowerCase() === '$.name',
        )?.[1];
        this.errorMessage.set(nameErrors?.length ? nameErrors.join(' ') : problem.message);
      },
    });
  }
}
