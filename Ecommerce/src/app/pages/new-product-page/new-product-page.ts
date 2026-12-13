import { Component, inject, signal } from '@angular/core';
import {MatButtonModule} from '@angular/material/button';
import {MatCardModule} from '@angular/material/card';
import {MatFormFieldModule} from '@angular/material/form-field';
import {MatInputModule} from '@angular/material/input';
import {MatIconModule} from '@angular/material/icon';
import {MatSelectModule} from '@angular/material/select';
import { MatSnackBar } from '@angular/material/snack-bar';
import { form, required, FormField } from '@angular/forms/signals';
import { GetCategoryResponse } from '../../interfaces/caterory-dtos';
import { CategoryService } from '../../services/category-service';
import { ProductService } from '../../services/product-service';
import { CreateProductRequest } from '../../interfaces/product-dtos';
import { getErrorMessage } from '../../utils/http-error';

@Component({
  imports: [MatCardModule, MatButtonModule, MatFormFieldModule, MatInputModule, MatIconModule, MatSelectModule, FormField],
  selector: 'app-new-product-page',
  styleUrl: './new-product-page.scss',
  templateUrl: './new-product-page.html',
})
export class NewProductPage {

  private initialData = {
    categoryId: '0',
    name: '',
    price: 0,
    stockQuantity: '',
    image: null,

  };

  private productModel = signal(this.initialData);
  protected productForm = form(this.productModel, (field) => {
    required(field.categoryId);
    required(field.name);
    required(field.price);
    required(field.stockQuantity);
  });

  protected selectedFile = signal<File | null>(null);
  protected categories = signal<GetCategoryResponse[]>([]);
  protected categoryService = inject(CategoryService);
  protected productService = inject(ProductService);
  private _snackbar = inject(MatSnackBar);


  constructor() {
    this.categoryService.getAll().subscribe({
      next: resp => this.categories.set(resp),
      error: (e) => console.log(e.error)
    });
  }

  onFileSelected(event: Event): void {
    const input = event.target as HTMLInputElement

    if (input.files && input.files.length > 0) this.selectedFile.set(input.files[0]);
  }

  createProduct(): void {
    const {categoryId, name, price, stockQuantity} = this.productForm().value();
    const req: CreateProductRequest = {
      categoryId: Number(categoryId),
      name,
      price: Number(price),
      stockQuantity: Number(stockQuantity),
    }
    if (this.selectedFile()) req.image = this.selectedFile()!

    this.productService.create(req).subscribe({
      next: () => {
        this._snackbar.open('Producto Creado!', 'ok', {
          horizontalPosition: 'right',
          verticalPosition: 'top',
          duration: 2000
        })
        this.cleanForm();
      },
      error: (e) => this._snackbar.open(getErrorMessage(e), 'ok', {
        horizontalPosition: 'right',
        verticalPosition: 'top',
        duration: 4000
      })
    });
  }

  cleanForm(): void {
    this.productModel.set(this.initialData);
    this.productForm().reset();
    this.selectedFile.set(null);
  }
}
