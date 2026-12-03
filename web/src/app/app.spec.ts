import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { App } from './app';

describe('App', () => {
  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [App],
      providers: [provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
  });

  afterEach(() => TestBed.inject(HttpTestingController).verify());

  it('should create the app', () => {
    const fixture = TestBed.createComponent(App);
    const app = fixture.componentInstance;
    TestBed.inject(HttpTestingController)
      .expectOne('/api/health/database')
      .flush({ databaseAvailable: true });
    expect(app).toBeTruthy();
  });

  it('should render workspace navigation', async () => {
    const fixture = TestBed.createComponent(App);
    TestBed.inject(HttpTestingController)
      .expectOne('/api/health/database')
      .flush({ databaseAvailable: true });
    await fixture.whenStable();
    const compiled = fixture.nativeElement as HTMLElement;
    expect(compiled.querySelector('nav a')?.textContent).toContain('Inventory');
  });

  it('shows when readiness fails and clears the notice after a successful retry', () => {
    const fixture = TestBed.createComponent(App);
    const http = TestBed.inject(HttpTestingController);
    const page = fixture.nativeElement as HTMLElement;
    const url = '/api/health/database';

    http.expectOne(url).flush(null, { status: 503, statusText: 'Service Unavailable' });
    fixture.detectChanges();
    expect(page.querySelector('[role="alert"]')?.textContent).toContain(
      'Inventory API is unavailable',
    );

    page.querySelector<HTMLButtonElement>('.api-notice button')!.click();
    http.expectOne(url).flush({ databaseAvailable: true });
    fixture.detectChanges();
    expect(page.querySelector('.api-notice')).toBeNull();
  });
});
import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
