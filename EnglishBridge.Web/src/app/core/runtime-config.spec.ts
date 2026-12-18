import { environment } from '../../environments/environment';
import { loadRuntimeConfig } from './runtime-config';

function respond(body: string, ok = true): typeof fetch {
  return vi.fn().mockResolvedValue(new Response(body, { status: ok ? 200 : 404 })) as unknown as typeof fetch;
}

describe('loadRuntimeConfig', () => {
  afterEach(() => (environment.apiBaseUrl = '/api'));

  it('prend l’adresse de l’API dans config.json', async () => {
    await loadRuntimeConfig(respond('{"api_url":"https://api.example.test/"}'));
    expect(environment.apiBaseUrl).toBe('https://api.example.test/api');
  });

  it('garde /api sans fichier', async () => {
    await loadRuntimeConfig(respond('', false));
    expect(environment.apiBaseUrl).toBe('/api');
  });

  it('garde /api si le fichier n’est pas du JSON (page de repli du serveur de développement)', async () => {
    await loadRuntimeConfig(respond('<!doctype html>'));
    expect(environment.apiBaseUrl).toBe('/api');
  });

  it('garde /api si l’adresse est vide', async () => {
    await loadRuntimeConfig(respond('{"api_url":""}'));
    expect(environment.apiBaseUrl).toBe('/api');
  });

  it('garde /api si la requête échoue', async () => {
    await loadRuntimeConfig(vi.fn().mockRejectedValue(new TypeError('offline')) as unknown as typeof fetch);
    expect(environment.apiBaseUrl).toBe('/api');
  });
});
