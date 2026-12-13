import { DecimalPipe } from '@angular/common';
import { Component, computed, inject, signal } from '@angular/core';
import { MatButtonModule } from '@angular/material/button';
import { MatCardModule } from '@angular/material/card';
import { MatFormFieldModule } from '@angular/material/form-field';
import { MatIconModule } from '@angular/material/icon';
import { MatInputModule } from '@angular/material/input';
import { MatRadioModule } from '@angular/material/radio';
import { form, FormField, required } from '@angular/forms/signals';
import { Router, RouterLink } from '@angular/router';
import Swal from 'sweetalert2';
import { CreateOrderRequest } from '../../interfaces/ordert-dtos';
import { AuthService } from '../../services/auth-service';
import { CartService } from '../../services/cart-service';
import { OrderService } from '../../services/order-service';
import { getErrorMessage } from '../../utils/http-error';

@Component({
  imports: [MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatIconModule,
    MatRadioModule, FormField, RouterLink, DecimalPipe],
  selector: 'app-checkout-page',
  styleUrl: './checkout-page.scss',
  templateUrl: './checkout-page.html',
})
export class CheckoutPage {

  protected cartService = inject(CartService);
  private orderService = inject(OrderService);
  private auth = inject(AuthService);
  private router = inject(Router);

  // Método de pago: por ahora solo contra entrega.
  protected paymentMethod = signal('ContraEntrega');

  private deliveryModel = signal({
    name: this.auth.user()?.fullName ?? '',
    phone: '',
    address: '',
    notes: '',
  });
  protected deliveryForm = form(this.deliveryModel, (field) => {
    required(field.name);
    required(field.phone);
    required(field.address);
  });

  protected loading = signal(false);
  protected errorMessage = signal<string | null>(null);

  protected total = computed(() =>
    this.cartService.getItems().reduce((t, item) => t + item.price * item.quantity, 0)
  );
  protected subtotal = computed(() => this.total() / 1.19);
  protected taxes = computed(() => this.total() - this.subtotal());

  protected onSubmit(event: Event): void {
    event.preventDefault();
    if (this.cartService.getItems().length === 0) return;

    const { name, phone, address, notes } = this.deliveryForm().value();
    const problem = this.validate(name, phone, address, notes);
    if (problem) {
      this.errorMessage.set(problem);
      return;
    }

    this.errorMessage.set(null);
    this.loading.set(true);

    // El servidor calcula precios y total; solo enviamos producto y cantidad.
    const req: CreateOrderRequest = {
      details: this.cartService.getItems().map((item) => ({
        productId: item.productId,
        quantity: item.quantity,
      })),
      paymentMethod: this.paymentMethod(),
      deliveryName: name.trim(),
      deliveryPhone: phone.trim(),
      deliveryAddress: address.trim(),
      notes: notes.trim() || null,
    };

    this.orderService.create(req).subscribe({
      next: (resp) => {
        this.loading.set(false);
        this.cartService.cleanItems();
        Swal.fire({
          title: '¡Pedido confirmado!',
          text: resp.receiptQueued
            ? `Orden #${resp.orderId}. Pagarás en efectivo al recibir. Te enviamos el recibo a ${this.auth.user()?.email}.`
            : `Orden #${resp.orderId}. Pagarás en efectivo al recibir tu pedido.`,
          icon: 'success',
        }).then(() => this.router.navigate(['/purchase']));
      },
      error: (e) => {
        this.loading.set(false);
        this.errorMessage.set(getErrorMessage(e));
      },
    });
  }

  // Misma regla que aplica la API (la API es la que manda; esto solo ahorra un viaje).
  private validate(name: string, phone: string, address: string, notes: string): string | null {
    if (name.trim().length < 2) return 'Ingresa el nombre completo de quien recibe.';
    if (!/^[0-9+()\-\s]{7,20}$/.test(phone.trim())) return 'Ingresa un teléfono válido (7 a 20 dígitos).';
    if (address.trim().length < 5) return 'Ingresa la dirección de entrega.';
    if (notes.length > 500) return 'Las observaciones no pueden superar 500 caracteres.';
    return null;
  }
}
