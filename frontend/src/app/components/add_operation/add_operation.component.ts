import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from 'src/app/services/auth.service';
import { TricountsService } from 'src/app/services/tricounts.service';
import { SaveOperationRequest, TricountDto } from 'src/app/models/tricounts.models';

@Component({
    selector: 'app-add_operation',
    standalone: true,
    imports: [CommonModule, FormsModule],
    templateUrl: './add_operation.component.html',
    styleUrls: ['./add_operation.component.css']
})

export class AddOperationComponent {
    private route = inject(ActivatedRoute);
    private router = inject(Router);
    private tricountsService = inject(TricountsService);
    private authService = inject(AuthService);

    tricountId = 0;
    tricount: TricountDto | null = null;

    title = '';
    amount = 0;
    operationDate = new Date().toISOString().slice(0, 10); // YYYY-MM-DD
    initiator = 0;
    isSaving = false;
    errorMessage = '';


    private setTricount(tc: TricountDto): void {
        this.tricount = tc;

        const me = this.authService.getUserId();
        if (me != null && tc.participants.some(p => p.id === me)) {
            this.initiator = me;
        } else {
            this.initiator = tc.participants[0]?.id ?? 0;
        }
    }

    ngOnInit(): void {
        this.tricountId = Number(this.route.snapshot.paramMap.get('id')) || 0;
        if (!this.tricountId) {
            this.router.navigate(['/tricounts']);
            return;
        }

        const cached = this.tricountsService.getTricountFromCache(this.tricountId);
        if (cached) {
            this.setTricount(cached);
            return;
        }

        this.tricountsService.refreshFromBackend().subscribe({
            next: () => {
                const tc = this.tricountsService.getTricountFromCache(this.tricountId);
                if (tc) {
                    this.setTricount(tc);
                }
            },
            error: (err) => console.error(err)
        });
    }

    save(): void {
        this.errorMessage = '';

        const validationError = this.validate();
        if (validationError) {
            this.errorMessage = validationError;
            return;
        }

        if (!this.tricount) {
            return;
        }
        const req: SaveOperationRequest = {
            id: 0,
            tricount_id: this.tricountId,
            title: this.title.trim(),
            amount: this.amount,
            operation_date: this.operationDate,
            initiator: this.initiator,
            repartitions: this.tricount.participants.map(p => ({ user: p.id, weight: 1 }))
        };

        this.isSaving = true;

        this.tricountsService.saveOperation(req).subscribe({
            next: () => {
                this.isSaving = false;
                this.router.navigate(['/tricounts', this.tricountId]);
            },
            error: (err) => {
                console.error(err);
                this.isSaving = false;
                this.errorMessage = 'Erreur lors de la sauvegarde';
            }
        });
    }


    cancel(): void {
        this.router.navigate(['/tricounts', this.tricountId]);
    }

    get canSave(): boolean {
        return !!this.tricount
            && this.title.trim().length > 0
            && this.amount > 0
            && !!this.operationDate
            && this.initiator > 0
            && !this.isSaving;
    }

    private validate(): string {
        if (!this.tricount) return 'Tricount introuvable.';
        if (this.title.trim().length === 0) return 'Le titre est obligatoire.';
        if (!(this.amount > 0)) return 'Le montant doit être supérieur à 0.';
        if (!this.operationDate) return 'La date est obligatoire.';
        if (!(this.initiator > 0)) return 'Veuillez choisir un payeur.';
        return '';
    }


}