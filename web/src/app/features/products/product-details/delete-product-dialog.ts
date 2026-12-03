import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';

export interface DeleteProductDialogData {
  name: string;
  sku: string;
}

@Component({
  imports: [MatButtonModule, MatDialogModule],
  template: `
    <h2 mat-dialog-title>Delete product?</h2>
    <mat-dialog-content>
      <p>
        <strong>{{ product.name }}</strong> (SKU {{ product.sku }}) and its gallery images will be
        permanently deleted.
      </p>
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton type="button" cdkFocusInitial [mat-dialog-close]="false">Cancel</button>
      <button matButton="filled" type="button" class="delete-confirm" [mat-dialog-close]="true">
        Delete product
      </button>
    </mat-dialog-actions>
  `,
  styles: `
    .delete-confirm {
      background: var(--mat-sys-error);
      color: var(--mat-sys-on-error);
    }
  `,
})
export class DeleteProductDialog {
  protected readonly product = inject<DeleteProductDialogData>(MAT_DIALOG_DATA);
}
