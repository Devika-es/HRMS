import { Injectable } from '@angular/core';
import { Actions, createEffect, ofType } from '@ngrx/effects';
import { Router } from '@angular/router';
import { of } from 'rxjs';
import { switchMap, map, catchError, tap } from 'rxjs/operators';
import { login, loginSuccess, loginFailure, logout } from './auth.actions';
import { AuthService } from '../services/auth.service';
import { TokenService } from '../../core/services/token.service';

@Injectable()
export class AuthEffects {
  login$;
  loginSuccess$;
  logout$;

  constructor(
    private actions$: Actions,
    private authService: AuthService,
    private tokenService: TokenService,
    private router: Router
  ) {
    this.login$ = createEffect(() =>
      this.actions$.pipe(
        ofType(login),
        switchMap(({ credentials }) =>
          this.authService.login(credentials).pipe(
            map(result => {
              if (result.success) {
                this.tokenService.setTokens(result.data.token.accessToken, result.data.token.refreshToken);
                const roles = this.tokenService.getRoles();
                console.log('User roles after login:', roles);
                console.log('Dashboard route:', this.tokenService.getDashboardRoute());
                localStorage.setItem('hrms_user', JSON.stringify(result.data));
                return loginSuccess({ user: result.data });
              }
              return loginFailure({ error: result.message });
            }),
            catchError(err => of(loginFailure({ error: err.error?.message ?? 'Login failed' })))
          )
        )
      )
    );

    this.loginSuccess$ = createEffect(() =>
      this.actions$.pipe(
        ofType(loginSuccess),
        tap(() => {
          const urlTree = this.router.parseUrl(this.router.url);
          const currentPath = urlTree.root.children['primary']?.segments.map(s => s.path).join('/') ?? '';
          if (!currentPath.startsWith('auth')) return;

          const requestedRedirect = urlTree.queryParams['redirectUrl'];
          const redirectUrl = requestedRedirect && requestedRedirect !== '/dashboard/employee'
            ? requestedRedirect
            : this.tokenService.getDashboardRoute();
          this.router.navigateByUrl(redirectUrl);
        })
      ), { dispatch: false }
    );

    this.logout$ = createEffect(() =>
      this.actions$.pipe(
        ofType(logout),
        tap(() => {
          this.tokenService.clearTokens();
          localStorage.removeItem('hrms_user');
          this.router.navigate(['/auth/login']);
        })
      ), { dispatch: false }
    );
  }
}
