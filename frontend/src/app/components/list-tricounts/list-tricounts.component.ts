import { Component, OnInit } from '@angular/core';
import { CommonModule, NgFor, NgIf } from '@angular/common';
import { TricountsService } from 'src/app/services/tricounts.service';
import { TricountDto } from 'src/app/models/tricounts.models';
import { Router } from '@angular/router';
import { AuthService } from '../../services/auth.service';
import { ThemeService } from 'src/app/services/theme.service';

@Component({
  selector: 'app-list-tricounts',
  standalone: true,
  imports: [CommonModule, NgFor, NgIf],
  templateUrl: './list-tricounts.component.html',
  styleUrls: ['./list-tricounts.component.css']
})

export class ListTricountsComponent implements OnInit {

  tricounts: TricountDto[] = [];
  isLoading = true;

  isMenuOpen = false;

  userName: string | null = null;
  userEmail: string | null = null;

  constructor(
    private tricountsService: TricountsService,
    private router: Router,
    private authService: AuthService,
    private themeService: ThemeService
  ) { }

  get isDarkMode(): boolean {
    return this.themeService.isDark();
  }

  toggleTheme(): void {
    this.themeService.toggle();
  }

  ngOnInit(): void {

    this.userName = this.authService.getUserName();
    this.userEmail = this.authService.getUserEmail();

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
    this.tricountsService.refreshFromBackend().subscribe({
      next: () => {
        // tricounts$ fera le setTricount quand les données arriveront
        this.isLoading = false;
      },
      error: (err: any) => {
        console.error(err);
        this.isLoading = false;
      }
    });
  }

  getCreatorName(t: TricountDto): string {
    const creator = t.participants.find(p => p.id === t.creator);
    return creator ? creator.full_name : 'Unknown';
  }

  toggleMenu(): void {
    this.isMenuOpen = !this.isMenuOpen;
  }

  closeMenu(): void {
    this.isMenuOpen = false;
  }

  onLogout(): void {
    this.authService.logout();
    this.router.navigate(["/login"]);
  }


  resetDb() {
    const confirmed = confirm("Are you sure you want reset the database?");

    if (!confirmed) return;

    this.authService.resetDatabase().subscribe({
      next: () => {
        // logout
        this.authService.logout();
        this.router.navigate(["/login"]);

      },
      error: (err) => {
        console.error("Reset DB failed", err);
        alert("erreur lors du reset database.")
      }
    });
  }

  goToTricount(t: TricountDto) {
    this.router.navigate(['/tricounts', t.id])
  }

  goToAddTricount() {
    this.router.navigate(['/tricounts/new']);
  }

  get hasTricounts(): boolean {
    return this.tricounts.length > 0;
  }

}
