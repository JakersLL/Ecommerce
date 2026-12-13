import { DecimalPipe } from '@angular/common';
import { Component, computed, inject } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatDividerModule } from '@angular/material/divider';
import { MatIconModule } from '@angular/material/icon';
import { Router, RouterLink } from '@angular/router';
import { CartService } from '../../services/cart-service';
import { AuthService } from '../../services/auth-service';
import { WhatsappButtonComponent } from '../../components/whatsapp-button/whatsapp-button.component';

import Swal from 'sweetalert2';

@Component({
  imports: [MatCardModule, MatButtonModule, MatIconModule, MatDividerModule,RouterLink, DecimalPipe, WhatsappButtonComponent],
  selector: 'app-cart-page',
  styleUrl: './cart-page.scss',
  templateUrl: './cart-page.html',
})
export class CartPage {

  protected cartService = inject(CartService);
  private auth = inject(AuthService);
  private router = inject(Router);

  protected total = computed(() => 
    this.cartService.getItems().reduce(
      (total, item) => total + item.price * item.quantity, 0
    )
  )
    
  // Mensaje de WhatsApp con el contenido del carrito, para que el negocio sepa de qué pedido se habla.
  protected whatsappMessage = computed(() => {
    const items = this.cartService.getItems();
    if (items.length === 0) return 'Hola, quiero información sobre sus productos';
    const list = items.map((i) => `${i.quantity} x ${i.name}`).join(', ');
    return `Hola, tengo una consulta sobre mi pedido: ${list}`;
  })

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

    // Para comprar hay que iniciar sesión; el carrito se conserva y se vuelve a "Finalizar compra".
    if (!this.auth.isLoggedIn()) {
      Swal.fire({
        title: 'Inicia sesión para comprar',
        text: 'Tu carrito se conservará.',
        icon: 'info',
        confirmButtonText: 'Ir a iniciar sesión',
      }).then(() => this.router.navigate(['/login'], { queryParams: { returnUrl: '/checkout' } }));
      return;
    }

    this.router.navigate(['/checkout']);
  }
}
