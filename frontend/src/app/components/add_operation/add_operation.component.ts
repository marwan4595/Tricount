import { CommonModule } from '@angular/common';
import { Component, inject,ViewEncapsulation } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { ActivatedRoute, Router } from '@angular/router';
import { AuthService } from 'src/app/services/auth.service';
import { TricountsService } from 'src/app/services/tricounts.service';
import { OperationDto, SaveOperationRequest, TricountDto } from 'src/app/models/tricounts.models';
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

    fromWhomTouched = false;
    errorMessage = '';

    participantsSorted: { id: number; full_name: string }[] = [];
    repartitions: RepartitionVm[] = [];

    operationId = 0;
    showDeleteConfirm = false;

    get isEdit(): boolean {
        return this.operationId > 0;
    }

    private prefillFromOperation(op: OperationDto): void {
        this.title = op.title;
        this.amount = op.amount;
        this.operationDate = String(op.operation_date).slice(0, 10);
        this.initiator = op.initiator;

        const weightByUser = new Map(op.repartitions.map(r => [r.user, r.weight]));

        this.repartitions = this.participantsSorted.map(p => {
            const w = weightByUser.get(p.id) ?? 0;
            return {
                userId: p.id,
                name: p.full_name,
                selected: w > 0,
                weight: w,
            };
        });

        // si tout est décoché
        if (this.noParticipantSelected) {
            this.repartitions = this.participantsSorted.map(p => ({
                userId: p.id, name: p.full_name, selected: true, weight: 1
            }));
        }
    }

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

        // mode EDIT 
        if (this.isEdit) {
            const op = tc.operations.find(o => o.id === this.operationId);
            if (!op) {
                this.errorMessage = 'Operation not found.';
                return;
            }
            this.prefillFromOperation(op);
            return;
        }

        // mode ADD 
        this.repartitions = this.participantsSorted.map(p => ({
            userId: p.id,
            name: p.full_name,
            selected: true,
            weight: 1,
        }));
    }

    ngOnInit(): void {
        this.tricountId = Number(this.route.snapshot.paramMap.get('id')) || 0;
        this.operationId = Number(this.route.snapshot.paramMap.get('opId')) || 0;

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
        if (!this.canSave || !this.tricount) {
            return;
        }

        const req: SaveOperationRequest = {
            id: this.isEdit ? this.operationId : 0,
            tricount_id: this.tricountId,
            title: this.title.trim(),
            amount: this.amount!,
            operation_date: this.operationDate,
            initiator: this.initiator,
            repartitions: this.repartitions
                .filter(r => r.selected)
                .map(r => ({ user: r.userId, weight: r.weight })),
        };

        this.tricountsService.saveOperationOptimistic(req).subscribe({
            error: (err) => {
                console.error(err);
                this.errorMessage = 'Erreur lors de la sauvegarde';
            }
        });
        this.router.navigate(['/tricounts', this.tricountId]);
    }

    //cochage décochage de la checkbox
    toggleParticipant(userId: number, selected: boolean): void {
        this.fromWhomTouched = true;
        const r = this.repartitions.find(x => x.userId === userId);
        if (!r) {
            return;
        }

        r.selected = selected;
        r.weight = selected ? (r.weight || 1) : 0;
    }

    incWeight(userId: number): void {
        this.fromWhomTouched = true;
        const r = this.repartitions.find(x => x.userId === userId);
        if (!r) {
            return;
        }
        if (r.weight === 0) {
            r.weight = 1;
            r.selected = true;
            return;
        }

        r.weight += 1;
        r.selected = true;
    }

    decWeight(userId: number): void {
        this.fromWhomTouched = true;
        const r = this.repartitions.find(x => x.userId === userId);
        if (!r) {
            return;
        }
        if (r.weight === 0) {
            r.selected = false;
            return;
        }

        r.weight -= 1;

        if (r.weight === 0) {
            r.selected = false;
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

    openDeleteConfirm(): void {
        this.showDeleteConfirm = true;
    }

    closeDeleteConfirm(): void {
        this.showDeleteConfirm = false;
    }

    confirmDelete(): void {
        this.errorMessage = '';
        this.showDeleteConfirm = false;

        this.tricountsService.deleteOperation(this.operationId).subscribe({
            next: () => {
                this.router.navigate(['/tricounts', this.tricountId]);
            },
            error: (err) => {
                console.error(err);
                this.errorMessage = "Erreur lors de la suppression de l'opération";
            }
        });
    }

 
    private get tricountCreationDate(): string | null {
        if (!this.tricount) {
            return null;
        }
        return this.tricount.created_at;
    }

    cancel(): void {
        this.router.navigate(['/tricounts', this.tricountId]);
    }

    get minOperationDate(): string {
        if (!this.tricount?.created_at) return '';
        return String(this.tricount.created_at).slice(0, 10); // YYYY-MM-DD
    }

    get dateBeforeCreation(): boolean {
        const min = this.minOperationDate;
        if (!min || !this.operationDate) return false;
        return this.operationDate < min;
    }

    get noParticipantSelected(): boolean {
        return this.repartitions.filter(r => r.selected).length === 0;
    }

    get canSave(): boolean {
        return (
            !!this.tricount &&
            this.title.trim().length > 0 &&
            typeof this.amount === 'number' &&
            !isNaN(this.amount) &&
            this.amount >= 0.01 &&
            !!this.operationDate &&
            !this.dateBeforeCreation &&
            this.initiator > 0 &&
            !this.noParticipantSelected
        );
    }


}