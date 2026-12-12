import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../environments/environment.development';
import { CreateOrderRequest, GetOrderResponse } from '../interfaces/ordert-dtos';
import { Observable } from 'rxjs';

@Service()
export class OrderService {
    private http = inject(HttpClient);
    private endpoint = `${environment.apiUrl}/order`;

    
    create(request:CreateOrderRequest): Observable<number> {
            return this.http.post<number>(`${this.endpoint}/create`, request);
    
        }
        getAll(): Observable<GetOrderResponse[]> {
                return this.http.get<GetOrderResponse[]>(`${this.endpoint}/getAll`)
        }
}
