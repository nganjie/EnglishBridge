import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { FormControl } from '@angular/forms';
import { provideRouter } from '@angular/router';
import { AdminModule } from '../admin-module';
import { ImageField } from './image-field';

class Host {
  readonly url = new FormControl('', { nonNullable: true });
  readonly credit = new FormControl('', { nonNullable: true });
}

async function render() {
  await TestBed.configureTestingModule({
    imports: [AdminModule],
    providers: [provideZonelessChangeDetection(), provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
  }).compileComponents();
  const host = new Host();
  const fixture = TestBed.createComponent(ImageField);
  fixture.componentRef.setInput('url', host.url);
  fixture.componentRef.setInput('credit', host.credit);
  fixture.componentRef.setInput('alt', 'kitchen');
  fixture.detectChanges();
  await fixture.whenStable();
  return { fixture, host, element: fixture.nativeElement as HTMLElement, http: TestBed.inject(HttpTestingController) };
}

function pick(element: HTMLElement, file: File): void {
  const input = element.querySelector<HTMLInputElement>('input[type="file"]')!;
  Object.defineProperty(input, 'files', { value: [file], configurable: true });
  input.dispatchEvent(new Event('change'));
}

describe('ImageField', () => {
  it("envoie l'image choisie et met son adresse dans le champ, avec l'aperçu servi par l'API", async () => {
    const { fixture, host, element, http } = await render();

    pick(element, new File([new Uint8Array([0x89, 0x50])], 'cuisine.png', { type: 'image/png' }));
    const request = http.expectOne('/api/admin/media');
    expect(request.request.body instanceof FormData).toBe(true);
    request.flush({ success: true, error_code: null, error: null, message: null, data: { url: '/api/media/abc.png' } });
    await fixture.whenStable();

    expect(host.url.value).toBe('/api/media/abc.png');
    expect(element.querySelector('img')!.getAttribute('src')).toBe('/api/media/abc.png');
    expect(element.querySelector('#image-credit')).not.toBeNull();
  });

  it("affiche le refus d'un fichier qui n'est pas une image", async () => {
    const { fixture, host, element, http } = await render();

    pick(element, new File(['texte'], 'notes.png', { type: 'image/png' }));
    http.expectOne('/api/admin/media').flush(
      { success: false, error_code: 'media.invalid_file', error: null, message: null, data: null },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    expect(element.querySelector('.field__error')!.textContent).toContain('n’est pas une image');
    expect(host.url.value).toBe('');
  });

  it("retire l'image et son crédit", async () => {
    const { fixture, host, element } = await render();
    host.url.setValue('/api/media/abc.png');
    host.credit.setValue('Moi');
    fixture.detectChanges();
    await fixture.whenStable();

    element.querySelector<HTMLButtonElement>('button[aria-label="Retirer l’image"]')!.click();
    await fixture.whenStable();

    expect(host.url.value).toBe('');
    expect(host.credit.value).toBe('');
  });
});
