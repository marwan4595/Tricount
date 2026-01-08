import { Component, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, NgForm } from '@angular/forms';
import { Router } from '@angular/router';

import { TricountsService } from '../../services/tricounts.service';
import { UsersService } from '../../services/users.service';
import { AuthService } from '../../services/auth.service';

import { TricountDto, SaveTricountRequest } from '../../models/tricounts.models';
import { UserDto } from '../../models/user.models';

type TitleStatus = 'empty' | 'checking' | 'available' | 'notAvailable' | 'error';

@Component({
  selector: 'app-add-tricount',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './add-tricount.component.html',
  styleUrls: ['./add-tricount.component.css'],
})
export class AddTricountComponent implements OnInit {

  private tricountsService = inject(TricountsService);
  private usersService = inject(UsersService);
  private authService = inject(AuthService);
  private router = inject(Router);

  title = '';
  description = '';

  currentUserId: number | null = null;
  allUsers: UserDto[] = [];
  participants: UserDto[] = [];
  selectedUserIdToAdd: number | null = null;

  // état du titre (check async)
  titleStatus: TitleStatus = 'empty';
  private titleCheckTimeout: any;

  // état UI
  isSaving = false;

  ngOnInit(): void {
    this.currentUserId = this.authService.getUserId();

    this.usersService.getAllUsers().subscribe({
      next: users => {
        this.allUsers = users;

        // l'utilisateur courant est toujours participant
        const current = this.allUsers.find(u => u.id === this.currentUserId);
        if (current) {
          this.participants = [current];
        }
      },
      error: () => {
        console.log("erreur lors de l'initialisation des users disponible");
      }
    });
  }

  onTitleChange(value: string) {
    this.title = value;

    if (this.titleCheckTimeout) {
      clearTimeout(this.titleCheckTimeout);
    }

    if (!value || value.trim().length < 3) {
      this.titleStatus = 'empty';
      return;
    }

    this.titleStatus = 'checking';

    // pour éviter une requête à chaque frappe
    this.titleCheckTimeout = setTimeout(() => {
      this.tricountsService
        .checkTricountTitleAvailable(value.trim(), 0) // 0 = création
        .subscribe({
          next: available => {
            this.titleStatus = available ? 'available' : 'notAvailable';
          },
          error: () => {
            this.titleStatus = 'error';
          }
        });
    }, 400);
  }

  get isTitleInvalidForSave(): boolean {
    if (!this.title || this.title.trim().length < 3) return true;
    if (this.titleStatus === 'notAvailable') return true;
    if (this.titleStatus === 'checking') return true;
    return false;
  }

  get availableUsersToAdd(): UserDto[] {
    return this.allUsers.filter(
      u => !this.participants.some(p => p.id === u.id)
    );
  }

  isOwner(user: UserDto): boolean {
    return user.id === this.currentUserId;
  }

  addParticipant() {
    if (!this.selectedUserIdToAdd) return;
    const user = this.allUsers.find(u => u.id === this.selectedUserIdToAdd);
    if (!user) return;

    this.participants = [...this.participants, user];
    this.selectedUserIdToAdd = null;
  }

  removeParticipant(user: UserDto) {
    if (this.isOwner(user)) return; // on ne peut pas enlever l’owner
    this.participants = this.participants.filter(p => p.id !== user.id);
  }

  // submit

  onSubmit(form: NgForm) {
    if (form.invalid || this.isTitleInvalidForSave || !this.participants.length) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: SaveTricountRequest = {
      id: 0, // add
      title: this.title.trim(),
      description: this.description ? this.description.trim() : null,
      participants: this.participants.map(p => p.id),
    };

    this.isSaving = true;

    this.router.navigate(['/tricounts']);

    this.tricountsService.saveTricount(payload, [...this.participants], this.currentUserId!).subscribe({
      next: (saved: TricountDto) => {
        this.isSaving = false;
      },
      error: () => {
        this.isSaving = false;
        console.log("le tricount n'a pas été save.")
      }
    });
  }

  back() {
    this.router.navigate(['/tricounts']);
  }
}
