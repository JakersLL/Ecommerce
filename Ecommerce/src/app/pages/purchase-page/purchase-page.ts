import { DecimalPipe } from '@angular/common';
import { Component, inject, signal } from '@angular/core';
import { MatExpansionModule } from '@angular/material/expansion';
import { MatIconModule } from '@angular/material/icon';
import { GetOrderResponse } from '../../interfaces/ordert-dtos';
import { OrderService } from '../../services/order-service';
import { AuthService } from '../../services/auth-service';

@Component({
  imports: [MatExpansionModule, MatIconModule,DecimalPipe],
  selector: 'app-purchase-page',
  styleUrl: './purchase-page.scss',
  templateUrl: './purchase-page.html',
})
export class PurchasePage {

  private orderService = inject(OrderService)
  protected auth = inject(AuthService)
  protected orders = signal<GetOrderResponse[]>([])
  constructor() {
    this.orderService.getAll().subscribe({
      next: resp => this.orders.set(resp),
      error: (e) => console.log(e.error)
    });
  }
}
