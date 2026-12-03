import { Component, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MAT_DIALOG_DATA, MatDialogModule } from '@angular/material/dialog';

@Component({
  imports: [MatButtonModule, MatDialogModule],
  template: `
    <h2 mat-dialog-title>Discard unsaved changes?</h2>
    <mat-dialog-content>
      @if (pendingImages) {
        Unsaved changes and pending images will be lost.
      } @else {
        Your unsaved changes will be lost.
      }
    </mat-dialog-content>
    <mat-dialog-actions align="end">
      <button matButton cdkFocusInitial [mat-dialog-close]="false">Keep editing</button>
      <button matButton="filled" [mat-dialog-close]="true">Discard changes</button>
    </mat-dialog-actions>
  `,
})
export class DiscardProductChanges {
  protected readonly pendingImages = inject<boolean>(MAT_DIALOG_DATA);
}
