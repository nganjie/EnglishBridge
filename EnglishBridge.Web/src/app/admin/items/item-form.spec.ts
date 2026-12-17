import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { ComponentFixture, TestBed } from '@angular/core/testing';
import { DomainTreeDto, ItemDto } from '../../core/api/content-models';
import { provideRouter } from '@angular/router';
import { AdminModule } from '../admin-module';
import { ItemForm } from './item-form';

const TREE: DomainTreeDto[] = [
  {
    id: 'd1',
    name: 'Vie quotidienne',
    position: 0,
    is_active: true,
    version: 1,
    themes: [{ id: 't1', domain_id: 'd1', name: 'Famille', description: null, position: 0, is_active: true, version: 1, item_count: 0, lesson_count: 0 }],
  },
];

describe('ItemForm', () => {
  let fixture: ComponentFixture<ItemForm>;
  let http: HttpTestingController;
  let element: HTMLElement;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [AdminModule],
      providers: [provideZonelessChangeDetection(), provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();

    http = TestBed.inject(HttpTestingController);
    fixture = TestBed.createComponent(ItemForm);
    fixture.componentRef.setInput('tree', TREE);
    fixture.componentRef.setInput('defaultThemeId', 't1');
    await fixture.whenStable();
    element = fixture.nativeElement as HTMLElement;
  });

  afterEach(() => http.verify());

  function type(selector: string, value: string): void {
    const input = element.querySelector<HTMLInputElement>(selector)!;
    input.value = value;
    input.dispatchEvent(new Event('input'));
  }

  async function submit(): Promise<void> {
    element.querySelector<HTMLButtonElement>('button[type="submit"]')!.click();
    await fixture.whenStable();
  }

  it("n'envoie rien tant que les champs obligatoires et l'exemple sont vides", async () => {
    await submit();

    http.expectNone('/api/admin/items');
    expect(element.textContent).toContain('Obligatoire');
  });

  it("exige au moins un exemple quand on retire le dernier", async () => {
    type('#item-english', 'mother');
    type('#item-french', 'mère');
    element.querySelector<HTMLButtonElement>('button[aria-label="Retirer l\'exemple"]')!.click();
    await submit();

    http.expectNone('/api/admin/items');
    expect(element.textContent).toContain('Au moins un exemple');
  });

  it("crée l'élément puis propose d'ouvrir l'existant en cas de doublon", async () => {
    const opened: ItemDto[] = [];
    fixture.componentInstance.openExisting.subscribe((item) => opened.push(item));
    type('#item-english', 'Mother');
    type('#item-french', 'mère');
    type('#example-en-0', 'My mother is a teacher.');
    type('#example-fr-0', 'Ma mère est enseignante.');
    await submit();

    const request = http.expectOne('/api/admin/items');
    expect(request.request.body).toMatchObject({ theme_id: 't1', level: 'a1', type: 'word', english: 'Mother', phonetic: null });
    request.flush(
      { success: false, error_code: 'content.duplicate', error: null, message: null, data: { id: 'i1', english: 'mother' } },
      { status: 409, statusText: 'Conflict' },
    );
    await fixture.whenStable();

    expect(element.querySelector('[role="alert"]')!.textContent).toContain('existe déjà');
    Array.from(element.querySelectorAll<HTMLButtonElement>('button')).find((b) => b.textContent?.includes('Ouvrir'))!.click();
    expect(opened.map((i) => i.id)).toEqual(['i1']);
  });

  it("envoie le lien d'enregistrement et le drapeau de prononciation", async () => {
    type('#item-english', 'read');
    type('#item-french', 'lire');
    type('#example-en-0', 'I read every day.');
    type('#example-fr-0', 'Je lis tous les jours.');
    type('#item-audio', ' https://upload.wikimedia.org/x/En-uk-read.ogg ');
    element.querySelector<HTMLInputElement>('input[formcontrolname="pronunciation_check_needed"]')!.click();
    await submit();

    const request = http.expectOne('/api/admin/items');
    expect(request.request.body).toMatchObject({
      human_audio_url: 'https://upload.wikimedia.org/x/En-uk-read.ogg',
      pronunciation_check_needed: true,
    });
    request.flush({ success: true, data: null });
  });

  it("affiche l'erreur du serveur sous le lien d'enregistrement", async () => {
    type('#item-english', 'read');
    type('#item-french', 'lire');
    type('#example-en-0', 'I read every day.');
    type('#example-fr-0', 'Je lis tous les jours.');
    type('#item-audio', 'https://example.com/read.ogg');
    await submit();

    http.expectOne('/api/admin/items').flush(
      { success: false, error_code: 'validation.invalid', details: { human_audio_url: 'invalid' } },
      { status: 400, statusText: 'Bad Request' },
    );
    await fixture.whenStable();

    expect(element.querySelector('#item-audio')!.closest('.field')!.querySelector('.field__error')).not.toBeNull();
  });
});

