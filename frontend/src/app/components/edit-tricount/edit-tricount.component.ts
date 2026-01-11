import { Component, OnDestroy, OnInit, inject } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule, NgForm } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';

import { TricountsService } from '../../services/tricounts.service';
import { UsersService } from '../../services/users.service';
import { AuthService } from '../../services/auth.service';

import { TricountDto, SaveTricountRequest } from '../../models/tricounts.models';
import { UserDto } from '../../models/user.models';
import { Subscription } from 'rxjs';

type TitleStatus = 'empty' | 'checking' | 'available' | 'notAvailable' | 'error';

@Component({
  selector: 'app-edit-tricount',
  standalone: true,
  imports: [CommonModule, FormsModule],
  templateUrl: './edit-tricount.component.html',
  styleUrls: ['./edit-tricount.component.css']
})
export class EditTricountComponent implements OnInit, OnDestroy {

  private tricountsService = inject(TricountsService);
  private usersService = inject(UsersService);
  private authService = inject(AuthService);
  private router = inject(Router);
  private route = inject(ActivatedRoute);

  title = '';
  description = '';

  currentUserId: number | null = null;
  allUsers: UserDto[] = [];
  participants: UserDto[] = [];
  selectedUserIdToAdd: number | null = null;
  tricount: TricountDto | null = null;
  tricountId!: number;
  private sub?: Subscription;
  isLoading = true;

  // état du titre (check async)
  titleStatus: TitleStatus = 'empty';
  private titleCheckTimeout: any;

  // état UI
  isSaving = false;

  ngOnInit(): void {
    this.currentUserId = this.authService.getUserId();

    this.tricountId = Number(this.route.snapshot.paramMap.get('id'));

    if (Number.isNaN(this.tricountId) || this.tricountId <= 0) {
      this.router.navigate(['/tricounts']);
      console.error("Number.isNaN(this.tricountId) || this.tricountId <= 0")
      return;
    }

    // charge users (pour dropdown)
    this.usersService.getAllUsers().subscribe({
      next: users => this.allUsers = users,
      error: () => console.log("erreur lors de l'initialisation des users disponible")
    });

    // écoute cache
    this.sub = this.tricountsService.tricounts$.subscribe(list => {
      const tc = list.find(t => t.id === this.tricountId);
      if (tc) this.applyTricount(tc);
    });

    // charge si pas en cache
    const cached = this.tricountsService.getTricountFromCache(this.tricountId);
    if (cached) {
      this.applyTricount(cached);
    } else {
      this.tricountsService.refreshFromBackend().subscribe({
        next: () => { },
        error: (err: any) => {
          console.error(err);
          this.isLoading = false;
        }
      });
    }
  }

  ngOnDestroy(): void {
    this.sub?.unsubscribe();
  }

  private applyTricount(tc: TricountDto) {
    this.tricount = tc;
    this.title = tc.title;
    this.description = tc.description ?? '';
    this.participants = [...tc.participants];
    this.isLoading = false;
    this.titleStatus = 'available';
  }


  get availableUsersToAdd(): UserDto[] {
    return this.allUsers.filter(
      u => !this.participants.some(p => p.id === u.id)
    );
  }

  isOwner(user: UserDto): boolean {
    return user.id === this.tricount?.creator;
  }

  addParticipant() {
    if (!this.selectedUserIdToAdd) return;
    const user = this.allUsers.find(u => u.id === this.selectedUserIdToAdd);
    if (!user) return;

    this.participants = [...this.participants, user];
    this.selectedUserIdToAdd = null;
  }

  removeParticipant(user: UserDto) {
    if (this.isOwner(user)) return;
    if (this.isUsedInOperations(user.id)) return;

    this.participants = this.participants.filter(p => p.id !== user.id);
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
        .checkTricountTitleAvailable(value.trim(), this.tricountId)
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


  onSubmit(form: NgForm) {
    if (form.invalid || this.isTitleInvalidForSave || !this.participants.length) {
      form.control.markAllAsTouched();
      return;
    }

    const payload: SaveTricountRequest = {
      id: this.tricountId, // edit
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

  isUsedInOperations(userId: number): boolean {
    if (!this.tricount) return false; // en add -> pas d'op
    return this.tricount.operations.some(op =>
      op.initiator === userId ||
      op.repartitions.some(r => r.user === userId)
    );
  }

  back() {
    this.router.navigate(['/tricounts/', this.tricountId]);
  }
}
