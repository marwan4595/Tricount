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
    this.router.navigate(['/tricounts']);
  }

  private ensureNamesThenLoad(): void {
    const cached = this.tricountsService.getTricountFromCache(this.tricountId);
    if (cached) {
      this.buildNameMap(cached);
      this.loadBalance
      //remplir nom
      //charger la balance
      return;
    }

    //acces direct , F5, acces via click molette
    this.isLoading = true;
    this.tricountsService.refreshFromBackend().subscribe({
      next: () => {
        const tc = this.tricountsService.getTricountFromCache(this.tricountId);
        if (tc) {
          this.buildNameMap(tc);
          this.loadBalance();
          //remplir nom
          //charger la balance
        }
      },
      error: (err) => {
        console.error(err);
        this.isLoading = false;
      },
    }
    );

  }

  refresh(): void {
    this.ensureNamesThenLoad();
  }

  ngOnInit(): void {
    this.tricountId = Number(this.route.snapshot.paramMap.get('id'));
    if (!this.tricountId) {
      this.router.navigate(['/tricounts'])
      return;
    }
    this.ensureNamesThenLoad();
  }

  private buildNameMap(tc: TricountDto): void {
    this.nameById = new Map(tc.participants.map(p => [p.id, p.full_name]));
  }

  private loadBalance(): void {
    this.isLoading = true;

    this.tricountsService.getTricountBalance(this.tricountId).subscribe({
      next: (list: TricountBalanceDto[]) => {
        const maxAbs = Math.max(0, ...list.map(x => Math.abs(x.balance)));

        this.rows = list
          .map(x => {
            const bal = Math.round(x.balance * 100) / 100;
            const ratio = maxAbs === 0 ? 0 : Math.abs(bal) / maxAbs;
            return {
              name: this.nameById.get(x.user) ?? `User #${x.user}`,
              balance: bal,
              widthPct: ratio * 100, // % de la demicolonne
            };
          })
          .sort((a, b) => a.name.localeCompare(b.name, 'fr', { sensitivity: 'base' }));

        this.isLoading = false;
      },
      error: (err) => {
        console.error(err);
        this.isLoading = false;
      },
    });
  }

}
