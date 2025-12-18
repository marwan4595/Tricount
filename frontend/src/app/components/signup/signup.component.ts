import { CommonModule } from '@angular/common';
import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router, RouterLink } from '@angular/router';
import { AuthService } from 'src/app/services/auth.service';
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
    private router: Router
  ) { }

  onFullNameInput() {
    this.fullNameStatus = 'idle';
  }

  onEmailInput() {
    this.emailStatus = 'idle';
  }

  checkFullName(){
    const name = this.fullName.trim();
    if(name.length <3){
      this.fullNameStatus='idle';
      return;
    }

    this.fullNameStatus = 'checking';
    this.usersService.checkFullNameAvailable(name, 0).subscribe({
      next : (nameAvailable) => {
        this.fullNameStatus = nameAvailable ? 'available' : 'taken'
      }, error :()=>{this.fullNameStatus = 'error'}
    })
  }
  
  checkEmail() {
    const mail = this.email.trim();
    if(!mail){
      this.emailStatus = 'idle';
    }

    this.email = 'checking';
    this.usersService.checkEmailAvailable(mail, 0).subscribe({
      next : (emailAvailable)=>{
        this.emailStatus = emailAvailable ? 'available' : 'taken'
      }, error : ()=>{this.emailStatus = 'error'}
    })
  }
}
