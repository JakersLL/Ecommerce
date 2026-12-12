import { HttpClient } from '@angular/common/http';
import { inject, Service } from '@angular/core';
import { environment } from '../../environments/environment';
import { Observable } from 'rxjs';
import { GetCategoryResponse } from '../interfaces/caterory-dtos';

@Service()
export class CategoryService {

    private http = inject(HttpClient);
    private endpoint = `${environment.apiUrl}/category`;

    getAll(): Observable<GetCategoryResponse[]> {
        return this.http.get<GetCategoryResponse[]>(`${this.endpoint}/getAll`)
    }
}
