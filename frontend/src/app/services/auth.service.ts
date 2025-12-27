import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import { Observable, tap } from 'rxjs';
import { environment } from '../../environments/environment';


interface LoginRequest {
  email: string;
  password: string;
}

interface LoginResponse {
  token: string;
}

@Injectable({
  providedIn: 'root'
})
export class AuthService {
  private readonly apiUrl = environment.apiUrl;
  private readonly tokenKey = 'tricount_token';

  constructor(private http: HttpClient) { }

  login(email: string, password: string): Observable<LoginResponse> {
    const body: LoginRequest = { email, password };

    return this.http.post<LoginResponse>(`${this.apiUrl}/rpc/login`, body)
      .pipe(
        tap(res => {
          localStorage.setItem(this.tokenKey, res.token);
        })
      );
  }
  resetDatabase() {
    return this.http.post(`${this.apiUrl}/rpc/reset_database`, {});
  }

  logout() {
    localStorage.removeItem(this.tokenKey);
  }

  private decodeToken(): any | null {
    const token = localStorage.getItem(this.tokenKey);
    if (!token) return null;

    try {
      const payload = token.split('.')[1];
      return JSON.parse(atob(payload));
    } catch (e) {
      console.error("Invalid token", e);
      return null;
    }
  }

  getUserId(): number | null {
    const decoded = this.decodeToken();
    return decoded ? Number(decoded.nameid) : null;
  }
  getUserName(): string | null {
    const decoded = this.decodeToken();
    return decoded ? String(decoded.unique_name) : null;
  }
  getUserEmail(): string | null {
    const decoded = this.decodeToken();
    return decoded ? String(decoded.email) : null;
  }

  signup(email: string, password: string, full_name: string, iban?: string | null){
    return this.http.post<void>(`${this.apiUrl}/rpc/signup`,{
      email,password,full_name, iban: iban ?? null,
    })
  }
  getUserRole(): string | null {
    const decoded = this.decodeToken();
    return decoded ? String(decoded.role) : null;
  }


}
