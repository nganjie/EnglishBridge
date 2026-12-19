import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { provideZonelessChangeDetection } from '@angular/core';
import { TestBed } from '@angular/core/testing';
import { provideRouter } from '@angular/router';
import { AuditLogEntryDto } from '../../core/api/content-models';
import { AdminModule } from '../admin-module';
import { AuditLogPage } from './audit-log-page';

const ok = <T>(data: T) => ({ success: true, error_code: null, error: null, message: null, data });

function entry(id: string, action: AuditLogEntryDto['action'], canUndo: boolean): AuditLogEntryDto {
  return {
    id,
    occurred_at: '2026-12-19T10:00:00Z',
    actor_type: 'ai',
    actor_id: null,
    entity_type: 'Item',
    entity_id: 'item-1',
    action,
    before: action === 'created' ? null : { english: 'dog', level: 'a1' },
    after: action === 'deleted' ? null : { english: 'dog', level: 'b1' },
    can_undo: canUndo,
  };
}

describe('AuditLogPage', () => {
  async function render() {
    await TestBed.configureTestingModule({
      imports: [AdminModule],
      providers: [provideZonelessChangeDetection(), provideRouter([]), provideHttpClient(), provideHttpClientTesting()],
    }).compileComponents();
    const http = TestBed.inject(HttpTestingController);
    const fixture = TestBed.createComponent(AuditLogPage);
    fixture.detectChanges();
    http.expectOne((r) => r.url === '/api/admin/audit-log')
      .flush(ok({ meta: { offset: 0, limit: 50, total: 2 }, data: [entry('e2', 'updated', true), entry('e1', 'created', false)] }));
    await fixture.whenStable();
    return { fixture, http, el: fixture.nativeElement as HTMLElement };
  }

  it("n'offre l'annulation que sur la dernière action d'un contenu, puis recharge le journal", async () => {
    const { fixture, http, el } = await render();
    const undo = el.querySelectorAll<HTMLButtonElement>('button[aria-label="Annuler cette action"]');
    expect(undo.length).toBe(1);

    undo[0].click();
    http.expectOne({ method: 'POST', url: '/api/admin/audit-log/e2/undo' }).flush(ok(null));
    await fixture.whenStable();
    http.expectOne((r) => r.url === '/api/admin/audit-log')
      .flush(ok({ meta: { offset: 0, limit: 50, total: 0 }, data: [] }));
    await fixture.whenStable();

    expect(el.querySelector('[role=status]')?.textContent).toContain('Modification annulée : dog.');
    http.verify();
  });

  it("affiche la raison d'un refus", async () => {
    const { fixture, http, el } = await render();
    el.querySelector<HTMLButtonElement>('button[aria-label="Annuler cette action"]')!.click();
    http.expectOne('/api/admin/audit-log/e2/undo').flush(
      { success: false, error_code: 'audit.not_latest', error: null, message: null, data: null },
      { status: 409, statusText: 'Conflict' },
    );
    await fixture.whenStable();

    expect(el.querySelector('[role=alert]')?.textContent).toContain('Seule la dernière action');
    http.verify();
  });
});
