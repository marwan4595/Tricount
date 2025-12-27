import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable, shareReplay } from 'rxjs';
import { UserDto } from '../models/user.models';

@Injectable({
  providedIn: 'root',
})
export class UsersService {
  private http = inject(HttpClient);

  private _allUsers$?: Observable<UserDto[]>;

  getAllUsers(): Observable<UserDto[]> {
    if (!this._allUsers$) {
      this._allUsers$ = this.http
        .get<UserDto[]>('/rpc/get_all_users', {})
        .pipe(shareReplay(1)); // cache
    }
    return this._allUsers$;
  }

  checkEmailAvailable(email: string, userId = 0): Observable<boolean> {
    return this.http.post<boolean>('/rpc/check_email_available', {
      email, user_id: userId
    });
  }

  checkFullNameAvailable(fullName: string, userId = 0): Observable<boolean>{
    return this.http.post<boolean>('/rpc/check_full_name_available',{
      full_name: fullName,user_id: userId
    })

  }


}
