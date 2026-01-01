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

    
}