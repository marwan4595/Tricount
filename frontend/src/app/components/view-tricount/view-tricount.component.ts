import { Component, OnDestroy, OnInit } from '@angular/core';
import { Subscription } from 'rxjs';
import { TricountsService } from 'src/app/services/tricounts.service';
import { OperationDto, TricountBalanceDto, TricountDto } from 'src/app/models/tricounts.models';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { CommonModule } from '@angular/common';

@Component({
  selector: 'app-view-tricount',
  imports: [CommonModule],
  templateUrl: './view-tricount.component.html',
  styleUrl: './view-tricount.component.css'
})
export class ViewTricountComponent implements OnInit, OnDestroy {

  tricount: TricountDto | null = null;
  sortedOperations: OperationDto[] = [];
  isLoading = true;
  userId: number | null = null;
  canDelete = false;
  showDeleteConfirm = false;
  private tricountId!: number;
  private sub?: Subscription;
  balanceLoading = false;
  balance: TricountBalanceDto[] | null = null;
  private balanceLoadedOnce = false; // évite de relancer balance à chaque emission du subject

  constructor(
    private route: ActivatedRoute,
    private router: Router,
    private tricountsService: TricountsService,
    private authService: AuthService
  ) { }

  ngOnInit(): void {
    this.userId = this.authService.getUserId();
    this.tricountId = Number(this.route.snapshot.paramMap.get('id'));

    if (!this.tricountId) {
      this.router.navigate(['/tricounts']);
      console.error("impossible d'obtenir l'id du tricount selectionné");
      return;
    }

    // va ecouter le cache pour voir si le tricount a deja ete charger et l'afficher
    this.sub = this.tricountsService.tricounts$.subscribe(list => {
      const tc = list.find(t => t.id === this.tricountId);
      if (tc && !this.tricount) {
        this.setTricount(tc);
        this.canDeleteTricount();
        this.loadBalanceOptimistic();
        this.isLoading = false;
      }
    });

    // direct depuis le cache
    const cached = this.tricountsService.getTricountFromCache(this.tricountId);
    if (cached) {
      this.setTricount(cached);
      this.canDeleteTricount();
      this.loadBalanceOptimistic();
      this.isLoading = false;
      return;
    }
    // sinon refresh backend
    this.tricountsService.refreshFromBackend().subscribe({
      next: () => { /* le subscribe tricounts$ fera le setTricount */ },
      error: (err: any) => {
        console.error(err);
        this.isLoading = false;
      }
    });

  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  private setTricount(tc: TricountDto): void {
    this.tricount = tc;
    this.sortedOperations = [...tc.operations].sort((a, b) => {
      // tri par date d'operation DESC, puis ID DESC
      if (a.operation_date < b.operation_date) return 1;
      if (a.operation_date > b.operation_date) return -1;
      return b.id - a.id;
    })
  }


  refresh(): void {
    this.isLoading = true;

    this.tricountsService.refreshFromBackend().subscribe({
      next: () => {
        // tricounts$ fera le setTricount

        // ensuite on refresh la balance 
        this.tricountsService.loadTricountBalance(this.tricountId, true).subscribe({
          next: () => {
            this.balance = this.tricountsService.getBalanceFromCache(this.tricountId) ?? null;
            this.isLoading = false;
          },
          error: (err: any) => {
            console.error(err);
            this.isLoading = false;
          }
        });
      },
      error: (err: any) => {
        console.error(err);
        this.isLoading = false;
      }
    });
  }


  goBack(): void {
    this.router.navigate(['/tricounts']);
  }

  get totalExpenses(): number {
    if (!this.tricount) return 0;
    return this.tricount.operations.reduce((sum, o) => sum + o.amount, 0);
  }

  private loadBalanceOptimistic(): void {
    if (!this.tricount) return;
    if (this.balanceLoadedOnce) return;
    this.balanceLoadedOnce = true;

    // affiche si déjà en cache
    const cached = this.tricountsService.getBalanceFromCache(this.tricountId);
    if (cached) {
      this.balance = cached;
    }

    // refresh backend 
    this.balanceLoading = true;
    this.tricountsService.loadTricountBalance(this.tricountId).subscribe({
      next: () => {
        this.balance = this.tricountsService.getBalanceFromCache(this.tricountId) ?? null;
        this.balanceLoading = false;
      },
      error: (err) => {
        console.error(err);
        this.balanceLoading = false;
      }
    });
  }


  get myTotal(): number {
    if (!this.tricount || this.userId == null) return 0;

    let total = 0;
    for (const op of this.tricount.operations) {
      const totalWeight = op.repartitions.reduce((s, r) => s + r.weight, 0);
      const myRep = op.repartitions.find(r => r.user === this.userId);
      if (!myRep || totalWeight === 0) continue;

      const part = op.amount * (myRep.weight / totalWeight);
      total += part;
    }
    total = Math.round(total * 100) / 100; // pour arrondir à deux nombres apres la virgule 
    return total;
  }

  getPayerName(op: OperationDto): string {
    if (!this.tricount) return '';
    const u = this.tricount.participants.find(p => p.id === op.initiator);
    return u ? u.full_name : 'Unknown';
  }

  openDeleteConfirm() {
    this.showDeleteConfirm = true;
  }

  closeDeleteConfirm() {
    this.showDeleteConfirm = false;
  }

  canDeleteTricount() {
    const user = this.authService.getUserId();
    if (!user || !this.tricount) {
      this.canDelete = false;
      return;
    }
    const isAdmin = this.authService.getUserRole() === 'admin';
    const isOwner = this.tricount?.creator === user;
    this.canDelete = isAdmin || isOwner;
  }

  confirmDelete() {
    if (!this.tricount) {
      return;
    }

    this.showDeleteConfirm = false;
    this.tricountsService.deleteTricountOptimistic(this.tricountId).subscribe({
      error: () => alert('Delete Failed'),
    });
    this.router.navigate(['/tricounts']);
  }

  goToEditOperation(op: OperationDto): void {
    this.router.navigate(['/tricounts', this.tricountId, 'edit_operation', op.id]);
  }


  goToAddOperation() {
    this.router.navigate(['/tricounts', this.tricountId, 'add_operation']);
  }


  goToEditTricount() {
    this.router.navigate(['/tricounts', this.tricount?.id, 'edit']);
  }
  goToBalance(): void {
    if (!this.hasOperations) return;
    this.router.navigate(['/tricounts', this.tricountId, 'balance']);
  }

  get hasOperations(): boolean {
    return !!this.tricount && this.tricount.operations.length > 0;
  }

  get isAlone(): boolean {
    if (!this.tricount || this.userId == null) return false;

    // voir si je suis le seul participant 
    return this.tricount.participants.length === 1 && this.tricount.participants[0].id === this.userId;
  }

}
