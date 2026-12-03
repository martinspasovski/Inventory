import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { MatDialog } from '@angular/material/dialog';
import { provideRouter } from '@angular/router';
import { RouterTestingHarness } from '@angular/router/testing';
import { firstValueFrom } from 'rxjs';
import { routes } from '../../../app.routes';

describe('Categories workspace', () => {
  it('keeps a duplicate name visible and updates the existing row after a successful rename', async () => {
    TestBed.configureTestingModule({
      providers: [provideRouter(routes), provideHttpClient(), provideHttpClientTesting()],
    });
    const page = await RouterTestingHarness.create('/categories');
    const http = TestBed.inject(HttpTestingController);
    http.expectOne('/api/categories').flush([{ id: 2, name: 'Tools' }]);
    page.detectChanges();

    page
      .routeNativeElement!.querySelector<HTMLButtonElement>('[aria-label="Rename Tools"]')!
      .click();
    page.detectChanges();
    const dialog = document.querySelector('mat-dialog-container')!;
    const input = dialog.querySelector('input')!;
    const form = dialog.querySelector('form')!;
    const submit = () =>
      form.dispatchEvent(new Event('submit', { bubbles: true, cancelable: true }));

    input.value = 'Safety';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    submit();
    http
      .expectOne({ method: 'PUT', url: '/api/categories/2' })
      .flush(
        { errors: { name: ['This category name already exists.'] } },
        { status: 409, statusText: 'Conflict' },
      );
    page.detectChanges();
    expect(input.value).toBe('Safety');
    expect(dialog.querySelector('#category-name-error')?.textContent).toContain('already exists');

    input.value = '  Hand tools  ';
    input.dispatchEvent(new Event('input', { bubbles: true }));
    submit();
    const update = http.expectOne({ method: 'PUT', url: '/api/categories/2' });
    expect(update.request.body).toEqual({ name: 'Hand tools' });
    const closed = firstValueFrom(TestBed.inject(MatDialog).openDialogs[0].afterClosed());
    update.flush(null, { status: 204, statusText: 'No Content' });
    await closed;
    page.detectChanges();
    expect(
      page.routeNativeElement!.querySelector('[aria-label="Rename Hand tools"]'),
    ).not.toBeNull();
    http.verify();
  });
});
