import { Routes } from '@angular/router';
import { LayoutComponent } from './layout/layout.component';
import { ProductListPage } from './pages/product-list-page/product-list-page';
import { CartPage } from './pages/cart-page/cart-page';
import { PurchasePage } from './pages/purchase-page/purchase-page';
import { NewProductPage } from './pages/new-product-page/new-product-page';
import { LoginPage } from './pages/login-page/login-page';
import { RegisterPage } from './pages/register-page/register-page';
import { AdminPage } from './pages/admin-page/admin-page';
import { CheckoutPage } from './pages/checkout-page/checkout-page';
import { adminGuard, authGuard } from './guards/auth.guard';


export const routes: Routes = [
    {
        path: '',component:LayoutComponent, 
        children:[
            {path: '',component:ProductListPage,},
            {path: 'cart',component:CartPage,},
            {path: 'checkout',component:CheckoutPage, canActivate:[authGuard],},
            {path: 'login',component:LoginPage,},
            {path: 'register',component:RegisterPage,},
            {path: 'purchase',component:PurchasePage, canActivate:[authGuard],},
            {path: 'admin',component:AdminPage, canActivate:[adminGuard],},
            {path: 'newproduct',component:NewProductPage, canActivate:[adminGuard],},
            {path: '**', redirectTo: ''},
        ]
    }

];
