// src/app/routing/app.routing.ts
import { Routes } from '@angular/router';
import { LoginComponent } from '../components/login/login.component';
import { SignupComponent } from '../components/signup/signup.component';
import { ListTricountsComponent } from '../components/list-tricounts/list-tricounts.component';
import { ViewTricountComponent } from '../components/view-tricount/view-tricount.component';

export const appRoutes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'signup', component: SignupComponent },
  { path: 'tricounts', component: ListTricountsComponent },
  { path: 'tricounts/:id', component: ViewTricountComponent },
  { path: '', redirectTo: 'login', pathMatch: 'full' },
];

