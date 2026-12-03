import { inject, Injectable } from '@angular/core';
import { MatSnackBar } from '@angular/material/snack-bar';

const CONFIRMATION_DURATION_MS = 5000;

@Injectable({ providedIn: 'root' })
export class Notifications {
  private readonly snackBar = inject(MatSnackBar);

  confirm(message: string): void {
    this.snackBar.open(message, 'Dismiss', { duration: CONFIRMATION_DURATION_MS });
  }
}
