import { Injectable } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { BehaviorSubject, Observable, tap, map, catchError, throwError } from 'rxjs';
import { TricountDto, SaveTricountRequest } from '../models/tricounts.models';
import { environment } from '../../environments/environment';
import { TricountBalanceDto } from '../models/tricounts.models';
import { OperationDto, SaveOperationRequest } from '../models/tricounts.models';
import { UserDto } from '../models/user.models';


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
    saveTricount(req: SaveTricountRequest, participantDto: UserDto[], creatorId: number): Observable<TricountDto> {

        const isEdit = req.id > 0;

        const tempId = isEdit ? req.id : -Date.now();

        const optimisticTricount: TricountDto = {
            id: tempId,
            title: req.title,
            description: req.description,
            created_at: new Date().toISOString(),
            creator: creatorId,
            participants: participantDto,
            operations: [],
        }

        const index = this._tricounts.findIndex(t => t.id === req.id);
        if (isEdit && index >= 0) {
            this._tricounts[index] = { ...this._tricounts[index], ...optimisticTricount };;
        } else {
            this._tricounts.unshift(optimisticTricount);
        }

        this.notifyTricounts();

        return this.http
            .post<TricountDto>('/rpc/save_tricount', req)
            .pipe(
                tap(saved => {
                    if (!isEdit) {
                        // create: replace temp by saved
                        const tempIndex = this._tricounts.findIndex(t => t.id === tempId);
                        if (tempIndex >= 0) this._tricounts[tempIndex] = saved;
                        else this._tricounts.unshift(saved);
                    } else {
                        // edit: replace by saved
                        const editIndex = this._tricounts.findIndex(t => t.id === saved.id);
                        if (editIndex >= 0) this._tricounts[editIndex] = saved;
                        else this._tricounts.unshift(saved);
                    }
                    this.notifyTricounts();
                    this.refreshFromBackend().subscribe();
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

    private touchTricount(tricountId: number, tc: TricountDto): void {
        this.sortOperations(tc);
        this.invalidateBalance(tricountId);
        this.notifyTricounts();
    }

    saveOperationOptimistic(req: SaveOperationRequest): Observable<OperationDto> {
        const tc = this.getTricountFromCache(req.tricount_id);

        //------------------------------
        //             EDIT 
        if (req.id !== 0 && tc) {
            const idx = tc.operations.findIndex(o => o.id === req.id);
            const before = idx >= 0 ? tc.operations[idx] : null;

            // remplacement optimiste
            const optimistic: OperationDto = {
                id: req.id,
                title: req.title,
                amount: req.amount,
                operation_date: req.operation_date,
                initiator: req.initiator,
                created_at: before?.created_at ?? new Date().toISOString(),
                repartitions: req.repartitions,
            };

            if (idx >= 0) {
                tc.operations[idx] = optimistic;
            }
            else {
                tc.operations.unshift(optimistic);
            }

            this.touchTricount(req.tricount_id, tc);

            return this.http.post<OperationDto>('/rpc/save_operation', req).pipe(
                tap(saved => {
                    const tc2 = this.getTricountFromCache(req.tricount_id);
                    if (!tc2) {
                        return;
                    }
                    const i2 = tc2.operations.findIndex(o => o.id === saved.id);
                    if (i2 >= 0) {
                        tc2.operations[i2] = saved;
                    }
                    else {
                        tc2.operations.unshift(saved);
                    }
                    this.touchTricount(req.tricount_id, tc2);
                    this.syncAfterOperation(req.tricount_id);
                }),
                catchError(err => {
                    const tc3 = this.getTricountFromCache(req.tricount_id);
                    if (tc3) {
                        const i3 = tc3.operations.findIndex(o => o.id === req.id);
                        if (before && i3 >= 0) {
                            tc3.operations[i3] = before;
                        }
                        if (!before && i3 >= 0) {
                            tc3.operations.splice(i3, 1); // rollback insert
                        }
                        this.notifyTricounts();
                    }
                    return throwError(() => err);
                })
            );
        }

        //------------------------------
        //             ADD
        let tempId: number | null = null;

        if (tc) {
            tempId = -Date.now();
            const tempOp = this.buildTempOperation(req, tempId);
            tc.operations.unshift(tempOp);
            this.touchTricount(req.tricount_id, tc);
        }

        return this.http.post<OperationDto>('/rpc/save_operation', req).pipe(
            tap(
                saved => {
                    const tc2 = this.getTricountFromCache(req.tricount_id);
                    if (!tc2) {
                        return;
                    }
                    if (tempId != null) {
                        const idx = tc2.operations.findIndex(o => o.id === tempId);
                        if (idx >= 0) {
                            tc2.operations[idx] = saved;
                        } else {
                            tc2.operations.unshift(saved);
                        }
                    } else {
                        tc2.operations.unshift(saved);
                    }
                    this.touchTricount(req.tricount_id, tc2);
                    this.syncAfterOperation(req.tricount_id);
                }
            ),
            catchError(
                err => {
                    const tc3 = this.getTricountFromCache(req.tricount_id);
                    if (tc3 && tempId != null) {
                        const idx = tc3.operations.findIndex(o => o.id === tempId);
                        if (idx >= 0) {
                            tc3.operations.splice(idx, 1);
                        }
                        this.notifyTricounts();
                    }
                    return throwError(() => err);
                }
            )
        );
    }

    private notifyTricounts(): void {
        this.tricountsSubject.next([...this._tricounts]);
    }

    private sortOperations(tc: TricountDto): void {
        tc.operations.sort((a, b) => b.operation_date.localeCompare(a.operation_date));
    }

    private buildTempOperation(req: SaveOperationRequest, tempId: number): OperationDto {
        return {
            id: tempId,
            title: req.title,
            amount: req.amount,
            operation_date: req.operation_date,
            initiator: req.initiator,
            created_at: new Date().toISOString(),
            repartitions: req.repartitions,
        };
    }

    deleteTricountOptimistic(id: number): Observable<void> {
        const before = [...this._tricounts]; //copie les tricounts
        this._tricounts = this._tricounts.filter(t => t.id !== id) //remove du cache
        this.notifyTricounts();

        return this.http.post<void>('/rpc/delete_tricount', { tricount_id: id })
            .pipe(
                tap({
                    next: () => {
                        this.refreshFromBackend().subscribe();
                    },
                    error: () => {
                        this._tricounts = before; //rollback
                        this.notifyTricounts();
                    },
                })
            );
    }

    deleteOperationOptimistic(tricountId: number, operationId: number): Observable<void> {
        const tc = this.getTricountFromCache(tricountId);

        // rollback
        let removed: OperationDto | null = null;
        let removedIndex = -1;

        if (tc) {
            removedIndex = tc.operations.findIndex(o => o.id === operationId);
            if (removedIndex >= 0) {
                removed = tc.operations[removedIndex];
                tc.operations.splice(removedIndex, 1);
                this.invalidateBalance(tricountId);
                this.notifyTricounts();
            }
        }

        return this.http.post<void>('/rpc/delete_operation', { id: operationId }).pipe(
            tap(() => {
                this.invalidateBalance(tricountId);
                this.notifyTricounts();
                this.syncAfterOperation(tricountId);
            }),
            catchError(err => {
                if (tc && removed && removedIndex >= 0) {
                    tc.operations.splice(removedIndex, 0, removed);
                    this.notifyTricounts();
                }
                return throwError(() => err);
            })
        );
    }

    private syncAfterOperation(tricountId: number): void {
        this.refreshFromBackend().subscribe({
            next: () => {
                this.loadTricountBalance(tricountId, true).subscribe();
            }
        });
    }

}