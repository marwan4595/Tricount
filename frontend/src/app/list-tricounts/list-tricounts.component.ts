import { Component, OnInit } from '@angular/core';
import { CommonModule, NgFor, NgIf } from '@angular/common';
import { TricountsService } from 'src/app/services/tricounts.service';
import { TricountDto } from 'src/app/models/tricounts.models';

@Component({
  selector: 'app-list-tricounts',
  standalone: true,
  imports: [CommonModule, NgFor, NgIf],
  templateUrl: './list-tricounts.component.html',
  styleUrl: './list-tricounts.component.css'
})

export class ListTricountsComponent implements OnInit {
  tricounts: TricountDto[] = [];
  isLoading = true;

  constructor(private tricountsService: TricountsService) {}

  ngOnInit(): void {
    this.tricountsService.tricounts$.subscribe(list => { // Tous les composants abonnés à tricounts$ reçoivent automatiquement la nouvelle liste
      this.tricounts = list; // met à jour la variable tricounts garce à tricounts$
      this.isLoading = false;
    });
  }

  getFriendsLabel(t: TricountDto): string {
    // nb de participants sans l'utilisateur courant
    const nb = t.participants.length - 1;
    if (nb <= 0) return "you're alone";
    if (nb === 1) return 'with 1 friend';
    return `with ${nb} friends`;
  }

  refresh(): void {
    this.isLoading = true;
    this.tricountsService.refreshFromBackend();
  }

  getCreatorName(t: TricountDto): string {
  const creator = t.participants.find(p => p.id === t.creator);
  return creator ? creator.full_name : 'Unknown';
}

}
