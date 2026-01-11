import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { ActivatedRoute, Router } from '@angular/router';
import { TricountsService } from 'src/app/services/tricounts.service';
import { TricountBalanceDto, TricountDto } from 'src/app/models/tricounts.models';

type BalanceRowVm = {
  name: string;
  balance: number;
  widthPct: number; // 0..100 (dans la demi-largeur)
};

@Component({
  selector: 'app-balance',
  standalone: true,
  imports: [CommonModule],
  templateUrl: './balance.component.html',
  styleUrls: ['./balance.component.css']
})

export class BalanceComponent {

  tricountId!: number;
  isLoading = true;
  rows: BalanceRowVm[] = [];
  private nameById = new Map<number, string>();

  constructor(
    private router: Router,
    private route: ActivatedRoute,
    private tricountsService: TricountsService) {
  }

  goBack(): void {
    this.router.navigate(['/tricounts',this.tricountId]);
  }

  /**
   * Transforme la liste de balance recu du backend
   * -associe userid au nom via la map nameId
   * -arrondie le solde
   * -calcul la largeur de la barre pour le html
   * -trie par ordre alphabétique
   * @param list Liste des soldes par participant
   */
  private applyBalance(list: TricountBalanceDto[]): void {
    const maxAbs = Math.max(0, ...list.map(x => Math.abs(x.balance)));//plus gros montant pour largeur barre

    this.rows = list
      .map(x => {
        const abs = Math.abs(x.balance);
        const widthPct = maxAbs === 0 ? 0 : (abs / maxAbs) * 100; // % de la demi-colonne
        return {
          name: this.nameById.get(x.user) ?? `User #${x.user}`,
          balance: x.balance,
          widthPct
        };
      })
      .sort((a, b) => a.name.localeCompare(b.name, 'fr', { sensitivity: 'base' }));
  }

  ngOnInit(): void {
    this.tricountId = Number(this.route.snapshot.paramMap.get('id'));

    const cachedTc = this.tricountsService.getTricountFromCache(this.tricountId);
    if (cachedTc) {
      this.buildNameMap(cachedTc);
      this.loadBalanceOptimistic();
      return;
    }

    this.isLoading = true;
    this.tricountsService.refreshFromBackend().subscribe({
      next: () => {
        const tc = this.tricountsService.getTricountFromCache(this.tricountId);
        if (tc) this.buildNameMap(tc);
        this.loadBalanceOptimistic();
      },
      error: (err) => {
        console.error(err);
        this.isLoading = false;
      }
    });
  }

  refresh(): void {
    this.isLoading = true;
    this.tricountsService.loadTricountBalance(this.tricountId, true).subscribe({
      next: () => {
        const fresh = this.tricountsService.getBalanceFromCache(this.tricountId);
        if (fresh) this.applyBalance(fresh);
        this.isLoading = false;
      },
      error: (err) => {
        console.error(err);
        this.isLoading = false;
      }
    });
  }


  private buildNameMap(tc: TricountDto): void {
    this.nameById = new Map(tc.participants.map(p => [p.id, p.full_name]));
  }

  private loadBalanceOptimistic(): void {
    const cached = this.tricountsService.getBalanceFromCache(this.tricountId);
    if (cached) {
      this.applyBalance(cached);
      this.isLoading = false;
    }

    this.isLoading = true;
    this.tricountsService.loadTricountBalance(this.tricountId).subscribe({
      next: (loaded) => {
        if (loaded) {
          const fresh = this.tricountsService.getBalanceFromCache(this.tricountId);
          if (fresh) this.applyBalance(fresh);
        }
        this.isLoading = false;
      },
      error: (err) => {
        console.error(err);
        this.isLoading = false;
      }
    });
  }

}
