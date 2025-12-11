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
        .post<UserDto[]>('/rpc/get_all_users', {})
        .pipe(shareReplay(1)); // cache
    }
    return this._allUsers$;
  }
}
