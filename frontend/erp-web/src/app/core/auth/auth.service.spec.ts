import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../api/api.config';
import { AuthService } from './auth.service';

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

  it('signUp stores the returned token and the organisation name from the form', async () => {
    const signUpPromise = service.signUp({
      organisationName: 'Acme Corp',
      planCode: 'HRMS_ENTERPRISE',
      email: 'admin@acme.example',
      password: 'Passw0rd!23',
      firstName: 'Ada',
      lastName: 'Min',
    });

    const req = httpMock.expectOne(`${API_BASE_URL}/api/signup`);
    expect(req.request.method).toBe('POST');
    req.flush({ access_token: 'signup-token', organisationId: 'org-1' });
    await signUpPromise;

    expect(service.isAuthenticated()).toBe(true);
    expect(service.token()).toBe('signup-token');
    expect(service.organisationName()).toBe('Acme Corp');
  });

  it('logIn with a correct password and no MFA stores the token and reports mfaRequired: false', async () => {
    const logInPromise = service.logIn({ email: 'admin@acme.example', password: 'Passw0rd!23' });

    const req = httpMock.expectOne(`${API_BASE_URL}/api/login`);
    req.flush({ access_token: 'login-token', organisationId: 'org-1', organisationName: 'Acme Corp' });
    const result = await logInPromise;

    expect(result).toEqual({ mfaRequired: false });
    expect(service.isAuthenticated()).toBe(true);
    expect(service.token()).toBe('login-token');
  });

  // The server returns 200 with { mfaRequired: true } (not an error) when the
  // password was right but a code is still needed — logIn must NOT treat that as a
  // session and must leave the caller able to show a code-entry step.
  it('logIn reports mfaRequired: true without storing a token, when MFA is pending', async () => {
    const logInPromise = service.logIn({ email: 'admin@acme.example', password: 'Passw0rd!23' });

    const req = httpMock.expectOne(`${API_BASE_URL}/api/login`);
    req.flush({ mfaRequired: true });
    const result = await logInPromise;

    expect(result).toEqual({ mfaRequired: true });
    expect(service.isAuthenticated()).toBe(false);
    expect(service.token()).toBeNull();
  });

  it('logout clears the token and organisation name', async () => {
    const logInPromise = service.logIn({ email: 'admin@acme.example', password: 'Passw0rd!23' });
    httpMock.expectOne(`${API_BASE_URL}/api/login`).flush({ access_token: 't', organisationId: 'org-1', organisationName: 'Acme Corp' });
    await logInPromise;

    service.logout();

    expect(service.isAuthenticated()).toBe(false);
    expect(service.token()).toBeNull();
    expect(localStorage.getItem('erp_access_token')).toBeNull();
  });

  it('reads the tenant id ("tid" claim) out of the stored token', async () => {
    // A minimal well-formed JWT payload — decodeJwt only cares about the middle segment.
    const payload = btoa(JSON.stringify({ tid: 'org-42' })).replace(/\+/g, '-').replace(/\//g, '_').replace(/=+$/, '');
    service.setToken(`header.${payload}.signature`);

    expect(service.organisationId()).toBe('org-42');
  });
});
