import { Component, inject, input, output } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatProgressBarModule } from '@angular/material/progress-bar';
import { EditorGallery } from './editor-gallery';

@Component({
  selector: 'app-product-gallery',
  imports: [MatButtonModule, MatProgressBarModule],
  templateUrl: './product-gallery.html',
  styleUrl: './product-gallery.scss',
})
export class ProductGallery {
  protected readonly gallery = inject(EditorGallery);
  readonly locked = input(false);
  readonly retry = output<number>();
  readonly removeImage = output<number>();

  protected selectFiles(input: HTMLInputElement): void {
    if (input.files?.length) {
      this.gallery.add(input.files);
    }
    input.value = '';
  }
}
