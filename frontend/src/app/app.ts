import { Component, OnInit } from '@angular/core';
import { Store } from '@ngrx/store';
import { Observable } from 'rxjs';
import { map } from 'rxjs/operators';
import { TokenService } from './core/services/token.service';
import { loginSuccess } from './auth/store/auth.actions';
import { AuthResponse } from './auth/services/auth.service';

@Component({
  selector: 'app-root',
  standalone: false,
  templateUrl: './app.html',
  styleUrls: ['./app.css']
})
export class AppComponent implements OnInit {
  sidebarOpen = true;
  isLoggedIn$!: Observable<boolean>;

  constructor(private store: Store<{ auth: { user: AuthResponse | null } }>, private tokenService: TokenService) {
    // Rehydrate store synchronously in constructor so child components
    // have auth state available when their ngOnInit fires
    if (this.tokenService.isTokenValid()) {
      const decoded = this.tokenService.getDecodedToken();
      if (decoded) {
        const stored = localStorage.getItem('hrms_user');
        if (stored) {
          try {
            this.store.dispatch(loginSuccess({ user: JSON.parse(stored) }));
          } catch { /* ignore malformed stored data */ }
        }
      }
    }
  }

  ngOnInit(): void {
    this.isLoggedIn$ = this.store.select((state: any) => state.auth.user).pipe(
      map(user => !!user || this.tokenService.isTokenValid())
    );
  }
}
