import { HttpErrorResponse } from '@angular/common/http';

// Convierte un error HTTP en un texto legible para el usuario.
// La API responde { "message": "..." } en los errores de negocio.
export function getErrorMessage(error: unknown): string {
  if (error instanceof HttpErrorResponse) {
    if (error.status === 0) return 'No se pudo conectar con el servidor.';
    if (error.status === 429) return 'Demasiados intentos. Espera un minuto e intenta de nuevo.';
    if (error.status === 403) return 'No tienes permiso para realizar esta acción.';
    const msg = (error.error as { message?: string } | null)?.message;
    if (msg) return msg;
    // Errores de validación automáticos de ASP.NET (400 con "errors")
    const errors = (error.error as { errors?: Record<string, string[]> } | null)?.errors;
    if (errors) return Object.values(errors).flat()[0] ?? 'Datos inválidos.';
  }
  return 'Ocurrió un error inesperado. Intenta de nuevo.';
}
