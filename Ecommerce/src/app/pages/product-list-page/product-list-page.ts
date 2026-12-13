import { Component, effect, inject, signal } from '@angular/core';
import { MatIconModule } from '@angular/material/icon';
import { MatListModule } from '@angular/material/list';
import { GetCategoryResponse } from '../../interfaces/caterory-dtos';
import { CartItem, GetProductResponse, ReturnProductRequest } from '../../interfaces/product-dtos';
import { CategoryService } from '../../services/category-service';
import { ProductService } from '../../services/product-service';
import { CartService } from '../../services/cart-service';
import { MatSnackBar } from '@angular/material/snack-bar';
import { ProductCardComponent } from '../../components/product-card/product-card.component';
import { WhatsappButtonComponent } from '../../components/whatsapp-button/whatsapp-button.component';


@Component({
  imports: [MatIconModule, MatListModule, ProductCardComponent, WhatsappButtonComponent],
  selector: 'app-product-list-page',
  styleUrl: './product-list-page.scss',
  templateUrl: './product-list-page.html',
})
export class ProductListPage {
  protected categories = signal<GetCategoryResponse[]>([]);
  protected products = signal<GetProductResponse[]>([]);

  private categoryService = inject(CategoryService);
  private productService = inject(ProductService);
  private cartService = inject(CartService);
  private _snackBar = inject(MatSnackBar);

  protected categorySelected = signal<string>('0');

  constructor() {
    this.categoryService.getAll().subscribe({
      next: resp => this.categories.set(resp),
      error: (e) => console.log(e.error)
    });

    effect(() => {

      const req:ReturnProductRequest = {
        categoryId:this.categorySelected()
      };
      
      this.productService.getAll(req).subscribe({
      next: resp => this.products.set(resp),
      error: (e) => console.log(e.error)

      });

    });
  }

  protected onAddToCart(product:GetProductResponse):void{
    const item:CartItem = {
      productId: product.productId,
      name: product.name,
      price: product.price,
      image:product.imageUrl,
      quantity: 1
    };
    this.cartService.addToCart(item);
    this._snackBar.open('Producto agregado al carrito!', 'ok', {
          horizontalPosition: 'center',
          verticalPosition: 'top',
          duration: 2000
        })
  }
}
