import { HttpErrorResponse, HttpInterceptorFn } from '@angular/common/http';
import { inject } from '@angular/core';
import { Router } from '@angular/router';
import { catchError, throwError } from 'rxjs';
import { environment } from '../../environments/environment';
import { AuthService } from '../services/auth-service';

// Agrega "Authorization: Bearer <token>" solo a las peticiones hacia nuestra API.
export const authInterceptor: HttpInterceptorFn = (req, next) => {
  const auth = inject(AuthService);
  const router = inject(Router);

  const token = auth.token();
  const isOurApi = req.url.startsWith(environment.apiUrl);
  const authReq = token && isOurApi
    ? req.clone({ setHeaders: { Authorization: `Bearer ${token}` } })
    : req;

  return next(authReq).pipe(
    catchError((error: HttpErrorResponse) => {
      // Token vencido o inválido en una ruta protegida: cerrar sesión e ir al login.
      // (El 401 del propio login significa "credenciales incorrectas" y no se toca.)
      if (error.status === 401 && token && !req.url.includes('/auth/')) {
        auth.logout(false);
        router.navigate(['/login'], { queryParams: { returnUrl: router.url } });
      }
      return throwError(() => error);
    })
  );
};
