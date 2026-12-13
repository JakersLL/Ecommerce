import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../environments/environment';
import { CreateOrderRequest, CreateOrderResponse, GetOrderResponse } from '../interfaces/ordert-dtos';
import { Observable } from 'rxjs';

@Service()
export class OrderService {
    private http = inject(HttpClient);
    private endpoint = `${environment.apiUrl}/order`;

    
    create(request:CreateOrderRequest): Observable<CreateOrderResponse> {
            return this.http.post<CreateOrderResponse>(`${this.endpoint}/create`, request);
    
        }
        getAll(): Observable<GetOrderResponse[]> {
                return this.http.get<GetOrderResponse[]>(`${this.endpoint}/getAll`)
        }
}
