import { DecimalPipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { Router, RouterLink } from '@angular/router';
import { CartService } from '../../services/cart-service';
import { OrderService } from '../../services/order-service';
import { AuthService } from '../../services/auth-service';
import { getErrorMessage } from '../../utils/http-error';
import { CreateOrderRequest } from '../../interfaces/ordert-dtos';

import Swal from 'sweetalert2';

@Component({
  imports: [MatCardModule, MatButtonModule, MatIconModule, MatDividerModule,RouterLink, DecimalPipe,],
  selector: 'app-cart-page',
  styleUrl: './cart-page.scss',
  templateUrl: './cart-page.html',
})
export class CartPage {

  protected cartService = inject(CartService);
  private orderService = inject(OrderService);
  private auth = inject(AuthService);
  private router = inject(Router);

  protected total = computed(() => 
    this.cartService.getItems().reduce(
      (total, item) => total + item.price * item.quantity, 0
    )
  )
    
  protected subtotal = computed(() => this.total() / 1.19)

  protected taxes = computed(() => this.total() - this.subtotal())

  protected increaseQuantity(productId: number): void {
    this.cartService.increaseQuantity(productId);
  }
  protected decreaseQuantity(productId: number): void {
    this.cartService.decreaseQuantity(productId);
  }
  protected removeItem(productId: number): void {
    this.cartService.removeItem(productId);
  }

  protected finishPurchase(): void {
    if (this.cartService.getItems().length === 0) return;

    // Para comprar hay que iniciar sesión; el carrito se conserva y se vuelve aquí.
    if (!this.auth.isLoggedIn()) {
      Swal.fire({
        title: 'Inicia sesión para comprar',
        text: 'Tu carrito se conservará.',
        icon: 'info',
        confirmButtonText: 'Ir a iniciar sesión',
      }).then(() => this.router.navigate(['/login'], { queryParams: { returnUrl: '/cart' } }));
      return;
    }

    // El servidor calcula precios y total; solo enviamos producto y cantidad.
    const req: CreateOrderRequest = {
      details: this.cartService.getItems()
        .map((item) => ({
        productId: item.productId,
        quantity: item.quantity
      }))
    }
    this.orderService.create(req).subscribe({
      next: resp =>{
        Swal.fire({
          title: "Compra Realizada!",
          text: `Numero de Orden: ${resp}`,
          icon: "success"
      });
      this.cartService.cleanItems()
    },
      error: (e) => Swal.fire({
        title: 'No se pudo completar la compra',
        text: getErrorMessage(e),
        icon: 'error'
      })
    });
  }
}
