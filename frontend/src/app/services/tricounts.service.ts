import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap, map } from 'rxjs';
import { TricountDto, SaveTricountRequest } from '../models/tricounts.models';
import { environment } from '../../environments/environment';
import { TricountBalanceDto } from '../models/tricounts.models';
import { OperationDto, SaveOperationRequest } from '../models/tricounts.models';


@Injectable({
    providedIn: 'root'
})
export class TricountsService {

    private readonly apiUrl = environment.apiUrl;

    //cache locale tricount
    private _tricounts: TricountDto[] = [];
    //cache locale balance
    private _balances = new Map<number, TricountBalanceDto[]>();

    private tricountsSubject = new BehaviorSubject<TricountDto[]>([]); // reservoir de données reactives vide
    tricounts$ = this.tricountsSubject.asObservable();

    constructor(private http: HttpClient) { }

    //chargement bloquant
    loadMyTricountsBlocking(): Observable<TricountDto[]> {
        return this.http.get<TricountDto[]>('/rpc/get_my_tricounts')
            .pipe( // pipe permet de transformer ou intercepter les données avant qu’elles arrivent à celui qui fera subscribe()
                tap(list => { // tap permet apres reception de la reponse serveur d'executer certaines action 
                    this._tricounts = list; // comme ici mettre à jour le cache local
                    this.tricountsSubject.next(this._tricounts); // et ici notifier les composants abonnés
                })
            );
    }

    // rafraichissement manuel avec bouton, non bloquant pour le reste de l'UI
    refreshFromBackend(): Observable<TricountDto[]> {
        return this.loadMyTricountsBlocking();
    }


    // renvoie un tricount depuis la cache
    getTricountFromCache(id: number): TricountDto | undefined {
        return this._tricounts.find(t => t.id === id);
    }

    //verifie si un titre est disponible pour un tricount
    checkTricountTitleAvailable(title: string, tricountId: number | 0): Observable<boolean> {

        const body = {
            title: title,
            tricount_id: tricountId,
        };

        return this.http
            .post<boolean>('/rpc/check_tricount_title_available', body);
    }


    // save add et edit avec mise à jour optimiste du cache
    saveTricount(req: SaveTricountRequest): Observable<TricountDto> {
        return this.http
            .post<TricountDto>('/rpc/save_tricount', req)
            .pipe(
                tap(saved => {
                    const index = this._tricounts.findIndex(t => t.id === saved.id);
                    if (index >= 0) {
                        // édition
                        this._tricounts[index] = saved;
                    } else {
                        // création
                        this._tricounts.unshift(saved);
                    }
                    this.tricountsSubject.next([...this._tricounts]);
                })
            );
    }

    deleteTricountOptimistic(id: number): Observable<void> {
        const before = [...this._tricounts]; //copie les tricounts
        this._tricounts = this._tricounts.filter(t => t.id !== id) //remove du cache
        this.tricountsSubject.next([...this._tricounts]); //notify

        return this.http.post<void>('/rpc/delete_tricount', { tricount_id: id })
            .pipe(
                tap({
                    next: () => {
                        this.refreshFromBackend().subscribe();
                    },
                    error: () => {
                        this._tricounts = before; //rollback
                        this.tricountsSubject.next([...this._tricounts]);//notify
                    },
                })
            );
    }

    getTricountBalance(tricountId: number): Observable<TricountBalanceDto[]> {
        return this.http.get<TricountBalanceDto[]>('/rpc/get_tricount_balance', {
            params: { tricount_id: tricountId.toString() }
        });
    }

    getBalanceFromCache(tricountId: number): TricountBalanceDto[] | undefined {
        return this._balances.get(tricountId);
    }

    invalidateBalance(tricountId: number): void {
        this._balances.delete(tricountId);
    }

    loadTricountBalance(tricountId: number, force = false): Observable<boolean> {
        if (!force && this._balances.has(tricountId)) {
            return new Observable<boolean>((sub) => {
                sub.next(false);   // pas de backend
                sub.complete();
            });
        }

        return this.getTricountBalance(tricountId).pipe(
            tap(balance => this._balances.set(tricountId, balance)),
            map(() => true) // backend
        );
    }

    saveOperation(req: SaveOperationRequest): Observable<OperationDto> {
        return this.http.post<OperationDto>('/rpc/save_operation', req);
    }


}