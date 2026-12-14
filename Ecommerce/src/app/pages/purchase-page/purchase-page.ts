import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatIconModule } from '@angular/material/icon';
import { MatSelectModule } from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { GetOrderResponse } from '../../interfaces/ordert-dtos';
import { OrderService } from '../../services/order-service';
import { AuthService } from '../../services/auth-service';
import { getErrorMessage } from '../../utils/http-error';

@Component({
  imports: [MatExpansionModule, MatIconModule, MatSelectModule, DecimalPipe],
  selector: 'app-purchase-page',
  styleUrl: './purchase-page.scss',
  templateUrl: './purchase-page.html',
})
export class PurchasePage {

  private orderService = inject(OrderService)
  protected auth = inject(AuthService)
  private snackbar = inject(MatSnackBar)
  protected statuses = ['Pendiente', 'En camino', 'Entregado', 'Cancelado']
  protected orders = signal<GetOrderResponse[]>([])
  constructor() {
    this.orderService.getAll().subscribe({
      next: resp => this.orders.set(resp),
      error: (e) => console.log(e.error)
    });
  }

  // "Entregado" y "Cancelado" son estados finales (la API también lo valida).
  protected isFinal(status: string): boolean {
    return status === 'Entregado' || status === 'Cancelado';
  }

  protected changeStatus(order: GetOrderResponse, status: string): void {
    if (status === order.status) return;
    this.orderService.updateStatus(order.orderId, status).subscribe({
      next: () => {
        this.orders.update(list => list.map(o => o.orderId === order.orderId ? { ...o, status } : o));
        this.snackbar.open(`Orden #${order.orderId}: ${status}`, 'ok', { duration: 3000, horizontalPosition: 'right', verticalPosition: 'top' });
      },
      error: (e) => this.snackbar.open(getErrorMessage(e), 'ok', { duration: 4000, horizontalPosition: 'right', verticalPosition: 'top' }),
    });
  }
}
