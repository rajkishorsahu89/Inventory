import { provideHttpClient } from '@angular/common/http';
import { HttpTestingController, provideHttpClientTesting } from '@angular/common/http/testing';
import { TestBed } from '@angular/core/testing';
import { API_BASE_URL } from '../api/api.config';
import { MfaService } from './mfa.service';

describe('MfaService', () => {
  let service: MfaService;
  let httpMock: HttpTestingController;
  const baseUrl = `${API_BASE_URL}/api/me/mfa`;

  beforeEach(() => {
    TestBed.configureTestingModule({
      providers: [provideHttpClient(), provideHttpClientTesting()],
    });
    service = TestBed.inject(MfaService);
    httpMock = TestBed.inject(HttpTestingController);
  });

  afterEach(() => httpMock.verify());

  it('getStatus GETs the base MFA route', async () => {
    const promise = service.getStatus();

    const req = httpMock.expectOne(baseUrl);
    expect(req.request.method).toBe('GET');
    req.flush({ enabled: true });

    expect(await promise).toEqual({ enabled: true });
  });

  it('enroll POSTs to /enroll and returns the secret and otpauth URI', async () => {
    const promise = service.enroll();

    const req = httpMock.expectOne(`${baseUrl}/enroll`);
    expect(req.request.method).toBe('POST');
    req.flush({ secret: 'ABCDEF', otpAuthUri: 'otpauth://totp/...' });

    expect(await promise).toEqual({ secret: 'ABCDEF', otpAuthUri: 'otpauth://totp/...' });
  });

  it('confirm POSTs the code and returns the one-time backup codes', async () => {
    const promise = service.confirm('123456');

    const req = httpMock.expectOne(`${baseUrl}/confirm`);
    expect(req.request.body).toEqual({ code: '123456' });
    req.flush({ backupCodes: ['AAAAA-BBBBB'] });

    expect(await promise).toEqual({ backupCodes: ['AAAAA-BBBBB'] });
  });

  it('disable POSTs the password to /disable', async () => {
    const promise = service.disable('MyPassword!');

    const req = httpMock.expectOne(`${baseUrl}/disable`);
    expect(req.request.body).toEqual({ password: 'MyPassword!' });
    req.flush(null);

    await promise;
  });

  it('regenerateBackupCodes POSTs the password and returns fresh codes', async () => {
    const promise = service.regenerateBackupCodes('MyPassword!');

    const req = httpMock.expectOne(`${baseUrl}/backup-codes/regenerate`);
    expect(req.request.body).toEqual({ password: 'MyPassword!' });
    req.flush({ backupCodes: ['CCCCC-DDDDD'] });

    expect(await promise).toEqual({ backupCodes: ['CCCCC-DDDDD'] });
  });
});
