import { Component, inject, signal } from '@angular/core';
import { ActivatedRoute, Router, RouterLink } from '@angular/router';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { email, form, FormField, required } from '@angular/forms/signals';
import Swal from 'sweetalert2';
import { AuthService } from '../../services/auth-service';
import { getErrorMessage } from '../../utils/http-error';

@Component({
  imports: [MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatIconModule, FormField, RouterLink],
  selector: 'app-login-page',
  styleUrl: './login-page.scss',
  templateUrl: './login-page.html',
})
export class LoginPage {

  private auth = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);

  private loginModel = signal({ email: '', password: '' });
  protected loginForm = form(this.loginModel, (field) => {
    required(field.email);
    email(field.email);
    required(field.password);
  });

  protected hidePassword = signal(true);
  protected loading = signal(false);
  protected errorMessage = signal<string | null>(null);

  protected onSubmit(event: Event): void {
    event.preventDefault();
    const { email: mail, password } = this.loginForm().value();

    if (!mail.trim() || !password) {
      this.errorMessage.set('Ingresa tu correo y tu contraseña.');
      return;
    }

    this.errorMessage.set(null);
    this.loading.set(true);

    this.auth.login({ email: mail.trim(), password }).subscribe({
      next: (resp) => {
        this.loading.set(false);
        Swal.fire({
          title: '¡Bienvenido de nuevo!',
          text: `Hola, ${resp.fullName}`,
          icon: 'success',
          timer: 1500,
          showConfirmButton: false,
        });
        const returnUrl = this.route.snapshot.queryParamMap.get('returnUrl');
        // Solo rutas internas: evita redirecciones a sitios externos.
        this.router.navigateByUrl(returnUrl && returnUrl.startsWith('/') && !returnUrl.startsWith('//') ? returnUrl : '/');
      },
      error: (e) => {
        this.loading.set(false);
        this.errorMessage.set(getErrorMessage(e));
      },
    });
  }
}
