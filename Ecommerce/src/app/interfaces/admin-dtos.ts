export interface UserResponse {
  userId: number;
  fullName: string;
  email: string;
  roleId: number;
  role: string;
  isActive: boolean;
  createdAt: string;
}
export interface CreateUserRequest {
  fullName: string;
  email: string;
  password: string;
  roleId: number;
  isActive: boolean;
}
export interface UpdateUserRequest {
  fullName: string;
  roleId: number;
  isActive: boolean;
  newPassword: string | null;
}
export interface RoleResponse {
  roleId: number;
  name: string;
  description: string | null;
  userCount: number;
  isSystem: boolean;
}
export interface CreateRoleRequest {
  name: string;
  description: string | null;
}
