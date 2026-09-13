import { HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { CandidateAuthService } from '../../modules/careers/candidate-auth.service';
import { AuthService } from './auth.service';

const CANDIDATE_PORTAL_PATH = '/api/candidate-portal/';

export const authInterceptor: HttpInterceptorFn = (req, next) => {
  // Candidate-portal calls carry the separate CandidateAuth token, never the
  // staff org-user one — the two are issued under different JWT schemes on the
  // backend (Program.cs) and would fail authentication if swapped.
  if (req.url.includes(CANDIDATE_PORTAL_PATH)) {
    const candidateToken = inject(CandidateAuthService).token();
    return candidateToken
      ? next(req.clone({ setHeaders: { Authorization: `Bearer ${candidateToken}` } }))
      : next(req);
  }

  const token = inject(AuthService).token();

  if (!token) {
    return next(req);
  }

  return next(req.clone({ setHeaders: { Authorization: `Bearer ${token}` } }));
};
