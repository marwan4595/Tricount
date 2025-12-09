import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap } from 'rxjs';
import { TricountDto } from '../models/tricounts.models';
import { environment } from '../../environments/environment';


@Injectable({
    providedIn: 'root'
})
export class TricountsService {

    private readonly apiUrl = environment.apiUrl;

    //cache locale
    private _tricounts: TricountDto[] = [];

    private tricountsSubject = new BehaviorSubject<TricountDto[]>([]); // reservoir de données reactives vide
    tricounts$ = this.tricountsSubject.asObservable();

    constructor(private http: HttpClient) { }

    //chargement bloquant
    loadMyTricountsBlocking(): Observable<TricountDto[]> {
        return this.http.get<TricountDto[]>(`${this.apiUrl}/rpc/get_my_tricounts`)
            .pipe( // pipe permet de transformer ou intercepter les données avant qu’elles arrivent à celui qui fera subscribe()
                tap(list => { // tap permet apres reception de la reponse serveur d'executer certaines action 
                    this._tricounts = list; // comme ici mettre à jour le cache local
                    this.tricountsSubject.next(this._tricounts); // et ici notifier les composants abonnés
                })
            );
    }

    // rafraichissement manuel avec bouton, non bloquant pour le reste de l'UI
    refreshFromBackend(): void {
        this.http.get<TricountDto[]>(`${this.apiUrl}/rpc/get_my_tricounts`)
            .subscribe({
                next: list => {
                    this._tricounts = list;
                    this.tricountsSubject.next(this._tricounts);
                },
                error: err => console.error('Refresh tricounts failed', err)
            });
    }

}