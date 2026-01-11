import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { finalize, switchMap } from 'rxjs';
import { AuthService } from 'src/app/services/auth.service';
import { TricountsService } from 'src/app/services/tricounts.service';
import { UsersService } from 'src/app/services/users.service';


type Status = 'idle' | 'checking' | 'available' | 'taken' | 'error';

@Component({
  selector: 'app-signup',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './signup.component.html',
  styleUrl: './signup.component.css'
})
export class SignupComponent {

  fullName = '';
  email = '';
  password = '';
  confirmPassword = '';
  iban = '';

  fullNameStatus: Status = 'idle';
  emailStatus: Status = 'idle';

  isLoading = false;
  errorMessage: string | null = null;

  constructor(
    private authservice: AuthService,
    private usersService: UsersService,
    private tricountService: TricountsService,
    private router: Router
  ) { }

  onFullNameInput() {
    this.fullNameStatus = 'idle';
  }

  onEmailInput() {
    this.emailStatus = 'idle';
  }

  checkFullName() {
    const name = this.fullName.trim();
    if (name.length < 3) {
      this.fullNameStatus = 'idle';
      return;
    }

    this.fullNameStatus = 'checking';
    this.usersService.checkFullNameAvailable(name, 0).subscribe({
      next: (nameAvailable) => {
        this.fullNameStatus = nameAvailable ? 'available' : 'taken'
      }, error: () => { this.fullNameStatus = 'error' }
    })
  }

  checkEmail() {
    const mail = this.email.trim();
    if (!mail) {
      this.emailStatus = 'idle';
      return;
    }

    this.emailStatus = 'checking';
    this.usersService.checkEmailAvailable(mail, 0).subscribe({
      next: (emailAvailable) => {
        this.emailStatus = emailAvailable ? 'available' : 'taken'
      }, error: () => { this.emailStatus = 'error' }
    })
  }

  passwordsMatch(): boolean {
    return this.password.length > 0 && this.password === this.confirmPassword;
  }

  submit() {
    this.errorMessage = null;

    if (this.emailStatus !== 'available' && this.fullNameStatus !== 'available') {
      this.errorMessage = "Email or Full Name already used";
      return;
    }

    if (!this.passwordsMatch()) {
      this.errorMessage = "The passwords do not match";
      return;
    }

    this.isLoading = true;

    const email = this.email.trim();
    const password = this.password;
    const fullName = this.fullName.trim();
    const iban = this.iban.trim() || null;

    this.authservice.signup(email, password, fullName, iban).pipe(
      switchMap(() => this.authservice.login(email, password)),
      switchMap(() => this.tricountService.loadMyTricountsBlocking()),
      finalize(() => this.isLoading = false)
    ).subscribe({
      next: () => {
        this.router.navigate(['/tricounts']);
      },
      error: () => {
        this.errorMessage = "Error during the account creation";
      }

    })
  }
  goBack(): void {
    this.router.navigate(['/login']);
  }
}
