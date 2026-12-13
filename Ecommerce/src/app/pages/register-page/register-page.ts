import { Component, inject, signal } from '@angular/core';
import { Router, RouterLink } from '@angular/router';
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
  selector: 'app-register-page',
  styleUrl: './register-page.scss',
  templateUrl: './register-page.html',
})
export class RegisterPage {

  private auth = inject(AuthService);
  private router = inject(Router);

  private registerModel = signal({ fullName: '', email: '', password: '', confirmPassword: '' });
  protected registerForm = form(this.registerModel, (field) => {
    required(field.fullName);
    required(field.email);
    email(field.email);
    required(field.password);
    required(field.confirmPassword);
  });

  protected hidePassword = signal(true);
  protected loading = signal(false);
  protected errorMessage = signal<string | null>(null);

  protected onSubmit(event: Event): void {
    event.preventDefault();
    const { fullName, email: mail, password, confirmPassword } = this.registerForm().value();

    const problem = this.validate(fullName, mail, password, confirmPassword);
    if (problem) {
      this.errorMessage.set(problem);
      return;
    }

    this.errorMessage.set(null);
    this.loading.set(true);

    this.auth.register({ fullName: fullName.trim(), email: mail.trim(), password }).subscribe({
      next: () => {
        this.loading.set(false);
        Swal.fire({
          title: '¡Registro exitoso!',
          text: 'Tu cuenta ha sido creada correctamente.',
          icon: 'success',
          confirmButtonText: 'Ir a la tienda',
        }).then(() => this.router.navigate(['/']));
      },
      error: (e) => {
        this.loading.set(false);
        this.errorMessage.set(getErrorMessage(e));
      },
    });
  }

  // Misma regla que aplica la API (la API es la que manda; esto solo ahorra un viaje).
  private validate(fullName: string, mail: string, password: string, confirm: string): string | null {
    if (fullName.trim().length < 2) return 'Ingresa tu nombre completo.';
    if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(mail.trim())) return 'El correo electrónico no es válido.';
    if (password.length < 8) return 'La contraseña debe tener al menos 8 caracteres.';
    if (!/[A-Za-z]/.test(password) || !/\d/.test(password)) return 'La contraseña debe incluir letras y números.';
    if (password !== confirm) return 'Las contraseñas no coinciden.';
    return null;
  }
}
