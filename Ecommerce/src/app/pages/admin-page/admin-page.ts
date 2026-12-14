import { Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatSelectModule } from '@angular/material/select';
import { MatSlideToggleModule } from '@angular/material/slide-toggle';
import { MatTabsModule } from '@angular/material/tabs';
import { MatSnackBar } from '@angular/material/snack-bar';
import { form, FormField, readonly, required } from '@angular/forms/signals';
import { RouterLink } from '@angular/router';
import Swal from 'sweetalert2';
import { RoleResponse, UserResponse } from '../../interfaces/admin-dtos';
import { AdminService } from '../../services/admin-service';
import { AuthService } from '../../services/auth-service';
import { getErrorMessage } from '../../utils/http-error';

@Component({
  imports: [MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatIconModule,
    MatSelectModule, MatSlideToggleModule, MatTabsModule, FormField, RouterLink],
  selector: 'app-admin-page',
  styleUrl: './admin-page.scss',
  templateUrl: './admin-page.html',
})
export class AdminPage {

  private admin = inject(AdminService);
  private snackbar = inject(MatSnackBar);
  protected auth = inject(AuthService);

  protected users = signal<UserResponse[]>([]);
  protected roles = signal<RoleResponse[]>([]);

  // ---------- Usuarios ----------
  // editingId = null -> creando un usuario nuevo; con valor -> editando ese usuario.
  protected editingId = signal<number | null>(null);
  protected isEditing = computed(() => this.editingId() !== null);

  private userModel = signal({ fullName: '', email: '', password: '' });
  protected userForm = form(this.userModel, (f) => {
    required(f.fullName);
    required(f.email);
    // Al editar, el correo no se puede cambiar.
    readonly(f.email, () => this.editingId() !== null);
  });
  protected userRoleId = signal<number | null>(null);
  protected userActive = signal(true);
  protected hidePassword = signal(true);
  protected userError = signal<string | null>(null);

  // ---------- Roles ----------
  private roleModel = signal({ name: '', description: '' });
  protected roleForm = form(this.roleModel, (f) => {
    required(f.name);
  });
  protected roleError = signal<string | null>(null);

  constructor() {
    this.loadAll();
  }

  private loadAll(): void {
    this.admin.getUsers().subscribe({ next: (r) => this.users.set(r), error: (e) => this.toast(getErrorMessage(e)) });
    this.admin.getRoles().subscribe({ next: (r) => this.roles.set(r), error: (e) => this.toast(getErrorMessage(e)) });
  }

  // ===== Usuarios =====
  protected startEdit(user: UserResponse): void {
    this.editingId.set(user.userId);
    this.userModel.set({ fullName: user.fullName, email: user.email, password: '' });
    this.userRoleId.set(user.roleId);
    this.userActive.set(user.isActive);
    this.userError.set(null);
  }

  protected resetUserForm(): void {
    this.editingId.set(null);
    this.userModel.set({ fullName: '', email: '', password: '' });
    this.userRoleId.set(null);
    this.userActive.set(true);
    this.userError.set(null);
  }

  protected saveUser(event: Event): void {
    event.preventDefault();
    const { fullName, email, password } = this.userForm().value();
    const roleId = this.userRoleId();

    if (fullName.trim().length < 2) return this.userError.set('Ingresa el nombre completo.');
    if (roleId === null) return this.userError.set('Selecciona un rol.');

    const id = this.editingId();
    if (id === null) {
      if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(email.trim())) return this.userError.set('El correo electrónico no es válido.');
      if (password.length < 8) return this.userError.set('La contraseña debe tener al menos 8 caracteres, con letras y números.');

      this.admin.createUser({
        fullName: fullName.trim(), email: email.trim(), password, roleId, isActive: this.userActive(),
      }).subscribe({
        next: () => { this.toast('Usuario creado'); this.resetUserForm(); this.loadAll(); },
        error: (e) => this.userError.set(getErrorMessage(e)),
      });
    } else {
      this.admin.updateUser(id, {
        fullName: fullName.trim(), roleId, isActive: this.userActive(), newPassword: password || null,
      }).subscribe({
        next: () => { this.toast('Usuario actualizado'); this.resetUserForm(); this.loadAll(); },
        error: (e) => this.userError.set(getErrorMessage(e)),
      });
    }
  }

  protected deleteUser(user: UserResponse): void {
    Swal.fire({
      title: `¿Eliminar a ${user.fullName}?`,
      text: 'Esta acción no se puede deshacer.',
      icon: 'warning',
      showCancelButton: true,
      confirmButtonText: 'Sí, eliminar',
      cancelButtonText: 'Cancelar',
    }).then((result) => {
      if (!result.isConfirmed) return;
      this.admin.deleteUser(user.userId).subscribe({
        next: () => { this.toast('Usuario eliminado'); this.loadAll(); },
        error: (e) => Swal.fire({ title: 'No se pudo eliminar', text: getErrorMessage(e), icon: 'error' }),
      });
    });
  }

  // ===== Roles =====
  protected saveRole(event: Event): void {
    event.preventDefault();
    const { name, description } = this.roleForm().value();
    if (name.trim().length < 2) return this.roleError.set('Ingresa el nombre del rol.');

    this.admin.createRole({ name: name.trim(), description: description.trim() || null }).subscribe({
      next: () => {
        this.toast('Rol creado');
        this.roleModel.set({ name: '', description: '' });
        this.roleError.set(null);
        this.loadAll();
      },
      error: (e) => this.roleError.set(getErrorMessage(e)),
    });
  }

  protected deleteRole(role: RoleResponse): void {
    Swal.fire({
      title: `¿Eliminar el rol ${role.name}?`,
      icon: 'warning',
      showCancelButton: true,
      confirmButtonText: 'Sí, eliminar',
      cancelButtonText: 'Cancelar',
    }).then((result) => {
      if (!result.isConfirmed) return;
      this.admin.deleteRole(role.roleId).subscribe({
        next: () => { this.toast('Rol eliminado'); this.loadAll(); },
        error: (e) => Swal.fire({ title: 'No se pudo eliminar', text: getErrorMessage(e), icon: 'error' }),
      });
    });
  }

  private toast(message: string): void {
    this.snackbar.open(message, 'ok', { duration: 3000, horizontalPosition: 'right', verticalPosition: 'top' });
  }
}
