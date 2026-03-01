import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

export interface Detail {
  id: number;
  title: string;
  category: string;
  tags: string;
  description: string;
}

export interface SuggestResponse {
  detail: Detail | null;
  explanation: string;
}

@Injectable({ providedIn: 'root' })
export class DetailService {

  // ⚠️ Change port to match your .NET app
  private baseUrl = 'https://localhost:7035';
  

  constructor(private http: HttpClient) {}

  getAllDetails(): Observable<Detail[]> {
    return this.http.get<Detail[]>(`${this.baseUrl}/details`);
  }

  searchDetails(query: string): Observable<Detail[]> {
    return this.http.get<Detail[]>(`${this.baseUrl}/details/search?q=${query}`);
  }

  suggestDetail(
    host: string,
    adjacent: string,
    exposure: string
  ): Observable<SuggestResponse> {
    return this.http.post<SuggestResponse>(`${this.baseUrl}/suggest-detail`, {
      hostElement: host,
      adjacentElement: adjacent,
      exposure: exposure
    });
  }
}