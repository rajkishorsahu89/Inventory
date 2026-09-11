import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../api/api.config';
import { AuthService } from './auth.service';

function tokenWithClaims(claims: Record<string, unknown>): string {
  const payload = btoa(JSON.stringify(claims)).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
  return `header.${payload}.signature`;
}

describe('AuthService', () => {
  let service: AuthService;
  let httpMock: HttpTestingController;

  beforeEach(() => {
    localStorage.clear();
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(AuthService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => {
    httpMock.verify();
    localStorage.clear();
  });

  it('starts unauthenticated when localStorage has no token', () => {
    expect(service.isAuthenticated()).toBe(false);
    expect(service.token()).toBeNull();
  });

  it('logIn stores the returned token', async () => {
    const logInPromise = service.logIn({ email: 'staff@platform.local', password: 'Passw0rd!23' });

    const req = httpMock.expectOne(`${API_BASE_URL}/api/admin/auth/login`);
    expect(req.request.method).toBe('POST');
    req.flush({ access_token: 'admin-token', staffUserId: 'staff-1', role: 'SuperAdmin' });
    await logInPromise;

    expect(service.isAuthenticated()).toBe(true);
    expect(service.token()).toBe('admin-token');
  });

  it('logout clears the token', async () => {
    const logInPromise = service.logIn({ email: 'staff@platform.local', password: 'Passw0rd!23' });
    httpMock.expectOne(`${API_BASE_URL}/api/admin/auth/login`).flush({ access_token: 't', staffUserId: 's', role: 'Support' });
    await logInPromise;

    service.logout();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.token()).toBeNull();
    expect(localStorage.getItem('erp_admin_access_token')).toBeNull();
  });

  it('isSuperAdmin is true when the staff_role claim is SuperAdmin', () => {
    service.setToken(tokenWithClaims({ staff_role: 'SuperAdmin' }));

    expect(service.staffRole()).toBe('SuperAdmin');
    expect(service.isSuperAdmin()).toBe(true);
  });

  it('isSuperAdmin is false when the staff_role claim is Support', () => {
    service.setToken(tokenWithClaims({ staff_role: 'Support' }));

    expect(service.staffRole()).toBe('Support');
    expect(service.isSuperAdmin()).toBe(false);
  });

  it('isSuperAdmin is false when there is no token at all', () => {
    expect(service.isSuperAdmin()).toBe(false);
  });

  it('extracts the staff email from the token', () => {
    const emailClaim = 'http://schemas.xmlsoap.org/ws/2005/05/identity/claims/emailaddress';
    service.setToken(tokenWithClaims({ [emailClaim]: 'staff@platform.local' }));

    expect(service.staffEmail()).toBe('staff@platform.local');
  });
});
