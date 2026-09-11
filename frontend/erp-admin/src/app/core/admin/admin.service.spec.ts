import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../api/api.config';
import { AdminService } from './admin.service';

// AdminService builds the query string itself and passes the whole thing as one
// url to HttpClient (no `params` option), so the mocked request's query string
// lives in req.request.url rather than a parsed HttpParams object — parse it here
// the same way a browser would.
function queryParams(url: string): URLSearchParams {
  return new URL(url, 'http://placeholder.invalid').searchParams;
}

describe('AdminService', () => {
  let service: AdminService;
  let httpMock: HttpTestingController;
  const baseUrl = `${API_BASE_URL}/api/admin`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AdminService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  describe('listOrganisations', () => {
    it('sends page and pageSize but omits search when it is blank', async () => {
      const promise = service.listOrganisations('', 2, 20);

      const req = httpMock.expectOne((r) => r.url.startsWith(`${baseUrl}/organisations`));
      const params = queryParams(req.request.url);
      expect(params.get('page')).toBe('2');
      expect(params.get('pageSize')).toBe('20');
      expect(params.has('search')).toBe(false);
      req.flush({ items: [], totalCount: 0, page: 2, pageSize: 20 });

      await promise;
    });

    it('trims and includes a non-blank search term', async () => {
      const promise = service.listOrganisations('  Acme  ', 1, 20);

      const req = httpMock.expectOne((r) => r.url.startsWith(`${baseUrl}/organisations`));
      expect(queryParams(req.request.url).get('search')).toBe('Acme');
      req.flush({ items: [], totalCount: 0, page: 1, pageSize: 20 });

      await promise;
    });

    it('resolves with the paged result from the server', async () => {
      const promise = service.listOrganisations('', 1, 20);

      const req = httpMock.expectOne((r) => r.url.startsWith(`${baseUrl}/organisations`));
      req.flush({
        items: [{ id: 'org-1', name: 'Acme Corp', createdAt: '2026-01-01', activeModuleCount: 3 }],
        totalCount: 1,
        page: 1,
        pageSize: 20,
      });

      const result = await promise;
      expect(result.totalCount).toBe(1);
      expect(result.items[0].name).toBe('Acme Corp');
    });
  });

  describe('getSubscription', () => {
    it('returns the subscription when the server has one', async () => {
      const promise = service.getSubscription('org-1');

      const req = httpMock.expectOne(`${baseUrl}/organisations/org-1/subscription`);
      req.flush({ planCode: 'HRMS_ENTERPRISE', status: 'Trial', startDate: '2026-01-01', trialEndsAt: '2026-01-15', convertedAt: null });

      expect(await promise).toEqual({
        planCode: 'HRMS_ENTERPRISE',
        status: 'Trial',
        startDate: '2026-01-01',
        trialEndsAt: '2026-01-15',
        convertedAt: null,
      });
    });

    // The controller returns a real 404 when an org has no subscription row —
    // getSubscription must turn that into a clean null, not throw, so the detail
    // page can show "no subscription record" instead of crashing.
    it('returns null (does not throw) on a 404', async () => {
      const promise = service.getSubscription('org-without-subscription');

      const req = httpMock.expectOne(`${baseUrl}/organisations/org-without-subscription/subscription`);
      req.flush(null, { status: 404, statusText: 'Not Found' });

      expect(await promise).toBeNull();
    });

    it('rethrows a non-404 error', async () => {
      const promise = service.getSubscription('org-1');

      const req = httpMock.expectOne(`${baseUrl}/organisations/org-1/subscription`);
      req.flush(null, { status: 500, statusText: 'Server Error' });

      await expect(promise).rejects.toBeTruthy();
    });
  });

  it('extendTrial POSTs the additional days', async () => {
    const promise = service.extendTrial('org-1', 7);

    const req = httpMock.expectOne(`${baseUrl}/organisations/org-1/subscription/extend-trial`);
    expect(req.request.body).toEqual({ additionalDays: 7 });
    req.flush(null);

    await promise;
  });

  it('activateModule and deactivateModule POST to the expected routes', async () => {
    const activatePromise = service.activateModule('org-1', 'HR');
    httpMock.expectOne(`${baseUrl}/organisations/org-1/modules/HR/activate`).flush(null);
    await activatePromise;

    const deactivatePromise = service.deactivateModule('org-1', 'HR');
    httpMock.expectOne(`${baseUrl}/organisations/org-1/modules/HR/deactivate`).flush(null);
    await deactivatePromise;
  });
});
