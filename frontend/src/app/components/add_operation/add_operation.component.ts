import { CommonModule } from '@angular/common';
import { Component, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from 'src/app/services/auth.service';
import { TricountsService } from 'src/app/services/tricounts.service';
import { SaveOperationRequest, TricountDto } from 'src/app/models/tricounts.models';

type RepartitionVm = {
    userId: number;
    name: string;
    selected: boolean;
    weight: number; // 0 si non sélectionné
};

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
    amount: number | null = null;
    operationDate = new Date().toISOString().slice(0, 10); // YYYY-MM-DD
    initiator = 0;

    submitted = false;
    errorMessage = '';

    participantsSorted: { id: number; full_name: string }[] = [];
    repartitions: RepartitionVm[] = [];

    private setTricount(tc: TricountDto): void {
        this.tricount = tc;

        this.participantsSorted = [...tc.participants].sort((a, b) =>
            a.full_name.localeCompare(b.full_name, 'fr', { sensitivity: 'base' })
        );

        const me = this.authService.getUserId();
        if (me != null && tc.participants.some(p => p.id === me)) {
            this.initiator = me;
        } else {
            this.initiator = tc.participants[0]?.id ?? 0;
        }

        this.repartitions = this.participantsSorted.map(p => ({
            userId: p.id,
            name: p.full_name,
            selected: true,
            weight: 1,
        }));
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
        this.submitted = true;
        this.errorMessage = '';

        if (!this.canSave || !this.tricount) {
            return;
        }

        const req: SaveOperationRequest = {
            id: 0,
            tricount_id: this.tricountId,
            title: this.title.trim(),
            amount: this.amount!,
            operation_date: this.operationDate,
            initiator: this.initiator,
            repartitions: this.repartitions
                .filter(r => r.selected)
                .map(r => ({ user: r.userId, weight: r.weight })),
        };


        this.tricountsService.saveOperation(req).subscribe({
            next: () => {
                this.router.navigate(['/tricounts', this.tricountId]);
            },
            error: (err) => {
                console.error(err);
                this.errorMessage = 'Erreur lors de la sauvegarde';
            }
        });
    }


    cancel(): void {
        this.router.navigate(['/tricounts', this.tricountId]);
    }

    get canSave(): boolean {
        return (
            !!this.tricount &&
            this.title.trim().length > 0 &&
            this.amount != null &&
            this.amount >= 0.01 &&
            !!this.operationDate &&
            !this.dateInvalid &&
            this.initiator > 0 &&
            this.repartitions.some(r => r.selected)
        );
    }

    //cochage décochage de la checkbox
    toggleParticipant(userId: number, selected: boolean): void {
        const r = this.repartitions.find(x => x.userId === userId);
        if (!r) {
            return;
        }

        r.selected = selected;
        if (!selected) {
            r.weight = 0;
        }
        if (selected && r.weight === 0) {
            r.weight = 1;
        }
    }

    incWeight(userId: number): void {
        const r = this.repartitions.find(x => x.userId === userId);
        if (!r || !r.selected) {
            return;
        }
        r.weight += 1;
    }

    decWeight(userId: number): void {
        const r = this.repartitions.find(x => x.userId === userId);
        if (!r || !r.selected) {
            return;
        }
        if (r.weight > 1) {
            r.weight -= 1;
        }
    }

    get totalWeight(): number {
        return this.repartitions
            .filter(r => r.selected)
            .reduce((sum, r) => sum + r.weight, 0);
    }

    //précalcule montant dans la répartition
    amountFor(r: RepartitionVm): number {
        const amt = this.amount ?? 0;
        const tw = this.totalWeight;
        if (!r.selected || r.weight === 0 || tw === 0 || amt <= 0) {
            return 0;
        }
        return (amt * r.weight) / tw;
    }


    private get tricountCreationDate(): string | null {
        if (!this.tricount) {
            return null;
        }
        return this.tricount.created_at;
    }

    get titleInvalid(): boolean {
        return this.submitted && this.title.trim().length === 0;
    }

    get amountInvalid(): boolean {
        if (!this.submitted) {
            return false;
        }
        if (this.amount == null) {
            return true;
        }
        return !(this.amount >= 0.01);
    }

    //check date
    get dateInvalid(): boolean {
        if (!this.submitted) {
            return false;
        }
        if (!this.operationDate) {
            return true;
        }

        const created = this.tricountCreationDate;
        if (!created) {
            return false;
        }

        // compare en YYYY-MM-DD 
        const createdDay = String(created).slice(0, 10);
        return this.operationDate < createdDay;
    }

    get fromWhomInvalid(): boolean {
        return this.submitted && this.repartitions.filter(r => r.selected).length === 0;
    }
}