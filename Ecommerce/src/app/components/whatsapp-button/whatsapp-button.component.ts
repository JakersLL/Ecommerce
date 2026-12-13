import { Component, computed, input } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { environment } from '../../../environments/environment';

// Botón flotante que abre una conversación de WhatsApp con el negocio.
@Component({
  selector: 'app-whatsapp-button',
  imports: [MatIconModule],
  styleUrl: './whatsapp-button.component.scss',
  templateUrl: './whatsapp-button.component.html',
})
export class WhatsappButtonComponent {

  // Mensaje que aparece escrito al abrir el chat (el cliente puede editarlo).
  readonly message = input('Hola, quiero información de su negocio');

  // encodeURIComponent convierte espacios, tildes y saltos de línea al formato de URL.
  protected readonly link = computed(
    () => `https://wa.me/${environment.whatsappNumber}?text=${encodeURIComponent(this.message())}`
  );
}
