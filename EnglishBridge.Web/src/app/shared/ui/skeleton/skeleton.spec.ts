import { Component, NgModule } from '@angular/core';
import { SharedModule } from '../../shared-module';
import { renderHost } from '../../ui-testing';

@Component({
  standalone: false,
  template: `<app-skeleton [lines]="3" /><app-skeleton variant="circle" [lines]="3" />`,
})
class Host {}

@NgModule({ declarations: [Host], imports: [SharedModule] })
class HostModule {}

describe('Skeleton', () => {
  it('est masqué aux lecteurs d’écran et rend le nombre de lignes demandé', async () => {
    const { el } = await renderHost(Host, HostModule);
    const [lines, circle] = Array.from(el.querySelectorAll('app-skeleton'));

    expect(lines.getAttribute('aria-hidden')).toBe('true');
    expect(lines.querySelectorAll('.skeleton__item').length).toBe(3);
    expect(circle.getAttribute('data-variant')).toBe('circle');
    expect(circle.querySelectorAll('.skeleton__item').length).toBe(1);
  });
});
