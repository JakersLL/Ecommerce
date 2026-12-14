import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { Observable } from 'rxjs';
import { environment } from '../../environments/environment';
import {
  CreateRoleRequest, CreateUserRequest, RoleResponse, UpdateUserRequest, UserResponse
} from '../interfaces/admin-dtos';

@Service()
export class AdminService {
    private http = inject(HttpClient);
    private endpoint = `${environment.apiUrl}/admin`;

    getUsers(): Observable<UserResponse[]> {
        return this.http.get<UserResponse[]>(`${this.endpoint}/users`);
    }
    createUser(request: CreateUserRequest): Observable<number> {
        return this.http.post<number>(`${this.endpoint}/users`, request);
    }
    updateUser(userId: number, request: UpdateUserRequest): Observable<void> {
        return this.http.put<void>(`${this.endpoint}/users/${userId}`, request);
    }
    deleteUser(userId: number): Observable<void> {
        return this.http.delete<void>(`${this.endpoint}/users/${userId}`);
    }

    getRoles(): Observable<RoleResponse[]> {
        return this.http.get<RoleResponse[]>(`${this.endpoint}/roles`);
    }
    createRole(request: CreateRoleRequest): Observable<number> {
        return this.http.post<number>(`${this.endpoint}/roles`, request);
    }
    deleteRole(roleId: number): Observable<void> {
        return this.http.delete<void>(`${this.endpoint}/roles/${roleId}`);
    }
}
