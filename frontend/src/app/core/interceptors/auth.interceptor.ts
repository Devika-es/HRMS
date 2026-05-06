import { Injectable } from '@angular/core';
import { HttpInterceptor, HttpRequest, HttpHandler, HttpEvent } from '@angular/common/http';
import { Observable } from 'rxjs';
import { TokenService } from '../services/token.service';

@Injectable()
export class AuthInterceptor implements HttpInterceptor {
  constructor(private tokenService: TokenService) {}

  intercept(req: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    const isPublicJobsGet =
      req.method === 'GET' &&
      /\/api\/v1\/recruitment\/jobs\/?$/.test(req.url);
    const isPublicCandidateApply =
      req.method === 'POST' &&
      req.url.includes('/api/v1/recruitment/candidates/apply');

    if (isPublicJobsGet || isPublicCandidateApply) {
      return next.handle(req);
    }

    const token = this.tokenService.getAccessToken();
    if (token) {
      return next.handle(req.clone({
        setHeaders: { Authorization: `Bearer ${token}` }
      }));
    }
    return next.handle(req);
  }
}
