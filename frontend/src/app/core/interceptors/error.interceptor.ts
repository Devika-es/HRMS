import { Injectable } from '@angular/core';
import { HttpInterceptor, HttpRequest, HttpHandler, HttpEvent, HttpErrorResponse } from '@angular/common/http';
import { Observable, throwError } from 'rxjs';
import { catchError, timeout } from 'rxjs/operators';
import { Router } from '@angular/router';

@Injectable()
export class ErrorInterceptor implements HttpInterceptor {
  constructor(private router: Router) {}

  intercept(req: HttpRequest<unknown>, next: HttpHandler): Observable<HttpEvent<unknown>> {
    return next.handle(req).pipe(
      timeout(30000),
      catchError((error: unknown) => {
        if (!(error instanceof HttpErrorResponse)) {
          return throwError(() => error);
        }

        const isPublicJobsGet =
          req.method === 'GET' &&
          /\/api\/v1\/recruitment\/jobs\/?$/.test(req.url);
        const isPublicCandidateApply =
          req.method === 'POST' &&
          req.url.includes('/api/v1/recruitment/candidates/apply');
        // Suppress 404 for /me — expected when user has no employee profile yet
        const isEmployeeMe =
          req.method === 'GET' &&
          req.url.includes('/api/v1/employees/me');

        if (error.status === 401 && !isPublicJobsGet && !isPublicCandidateApply) {
          this.router.navigate(['/auth/login'], { queryParams: { redirectUrl: this.router.url } });
        }

        // Don't re-throw 404 for /me — it's an expected "not found" case, not an error
        if (error.status === 404 && isEmployeeMe) {
          return throwError(() => error); // still throw so catchError in service works
        }

        return throwError(() => error);
      })
    );
  }
}
