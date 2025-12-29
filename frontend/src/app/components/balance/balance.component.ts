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
}
