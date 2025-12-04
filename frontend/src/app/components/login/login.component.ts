import { Component } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { CommonModule } from '@angular/common';
import { RouterLink } from '@angular/router';
import { AuthService } from 'src/app/services/auth.service';

@Component({
  selector: 'app-login',
  standalone: true,
  imports: [CommonModule, FormsModule, RouterLink],
  templateUrl: './login.component.html',
  styleUrl: './login.component.css'
})
export class LoginComponent {
  email = '';
  password = '';
  isLoading = false; // sert pour savoir si on desactive le bouton de connection ou non
  errorMessage: string | null = null; // le message d'erreur sous le formulaire

  constructor(private authService: AuthService) { }

  onSubmit(): void {
    this.errorMessage = null;

    //verifie si le formulaire est rempie
    if (!this.email || !this.password) {
      this.errorMessage = "Email and password required."
      return;
    }

    //desactive le bouton de connection
    this.isLoading = true;

    //verifie si une connection est possible avec les identifiants passé avec le service login
    this.authService.login(this.email, this.password).subscribe({
      next: res => {
        this.isLoading = false;
        console.log('Login OK, Token = ', res.token);
        //chargement de la list des tricounts
      },
      error: err => {
        this.isLoading = false;
        this.errorMessage = err.error?.message ?? 'identifaction invalide';
      }
    });
  }

  //function de connection rapide pour la view login
  quickLogin(email: string, password: string){
    this.email = email;
    this.password = password;
    this.onSubmit();
  }

  resetDb(){
    this.authService.resetDatabase().subscribe({
      next: () => alert("Database reset!"),
      error: () => alert("Reset failed!")
    });
  }
  
}
