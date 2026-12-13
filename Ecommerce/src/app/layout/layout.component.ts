import { Component, inject } from '@angular/core';
import {MatIconModule} from '@angular/material/icon';
import {MatButtonModule} from '@angular/material/button';
import {MatToolbarModule} from '@angular/material/toolbar';
import {MatBadgeModule} from '@angular/material/badge';
import {MatMenuModule} from '@angular/material/menu';
import { RouterLink, RouterOutlet } from '@angular/router';
import { CartService } from '../services/cart-service';
import { AuthService } from '../services/auth-service';

@Component({
  imports: [
    MatToolbarModule, MatButtonModule, MatIconModule, MatBadgeModule, MatMenuModule,
    RouterOutlet, RouterLink,
],
  selector: 'app-layout',
  styleUrl: './layout.component.scss',
  templateUrl: './layout.component.html',
})
export class LayoutComponent {

  protected cartService = inject(CartService);
  protected auth = inject(AuthService);

  protected logout(): void {
    this.cartService.cleanItems();
    this.auth.logout();
  }

}
