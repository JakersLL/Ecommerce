import { HttpClient } from '@angular/common/http';
import { computed, inject, Service, signal } from '@angular/core';
import { Router } from '@angular/router';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthResponse, LoginRequest, RegisterRequest } from '../interfaces/auth-dtos';

const SESSION_KEY = 'ecommerce.session';

@Service()
export class AuthService {

    private http = inject(HttpClient);
    private router = inject(Router);
    private endpoint = `${environment.apiUrl}/auth`;

    private session = signal<AuthResponse | null>(this.loadSession());

    readonly user = this.session.asReadonly();
    readonly isLoggedIn = computed(() => this.session() !== null);
    readonly isAdmin = computed(() => this.session()?.role === 'Admin');
    readonly token = computed(() => this.session()?.token ?? null);

    login(request: LoginRequest): Observable<AuthResponse> {
        return this.http.post<AuthResponse>(`${this.endpoint}/login`, request)
            .pipe(tap((resp) => this.saveSession(resp)));
    }

    register(request: RegisterRequest): Observable<AuthResponse> {
        return this.http.post<AuthResponse>(`${this.endpoint}/register`, request)
            .pipe(tap((resp) => this.saveSession(resp)));
    }

    logout(redirect = true): void {
        this.session.set(null);
        localStorage.removeItem(SESSION_KEY);
        if (redirect) this.router.navigate(['/']);
    }

    private saveSession(resp: AuthResponse): void {
        this.session.set(resp);
        localStorage.setItem(SESSION_KEY, JSON.stringify(resp));
    }

    // Recupera la sesión al recargar la página y descarta tokens vencidos.
    private loadSession(): AuthResponse | null {
        try {
            const raw = localStorage.getItem(SESSION_KEY);
            if (!raw) return null;
            const s = JSON.parse(raw) as AuthResponse;
            if (!s.token || new Date(s.expiresAt).getTime() <= Date.now()) {
                localStorage.removeItem(SESSION_KEY);
                return null;
            }
            return s;
        } catch {
            localStorage.removeItem(SESSION_KEY);
            return null;
        }
    }
}
