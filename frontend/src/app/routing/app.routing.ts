// src/app/routing/app.routing.ts
import { Routes } from '@angular/router';
import { LoginComponent } from '../components/login/login.component';
import { SignupComponent } from '../components/signup/signup.component';
import { ListTricountsComponent } from '../components/list-tricounts/list-tricounts.component';
import { ViewTricountComponent } from '../components/view-tricount/view-tricount.component';
import { AddTricountComponent } from '../components/add-tricount/add-tricount.component';
import { EditTricountComponent } from '../components/edit-tricount/edit-tricount.component';
import { BalanceComponent } from '../components/balance/balance.component';
import { AddOperationComponent } from '../components/add_operation/add_operation.component';

export const appRoutes: Routes = [
  { path: 'login', component: LoginComponent },
  { path: 'signup', component: SignupComponent },
  { path: 'tricounts', component: ListTricountsComponent },
  { path: 'tricounts/new', component: AddTricountComponent },
  { path: 'tricounts/:id', component: ViewTricountComponent },
  { path: 'tricounts/:id/edit', component: EditTricountComponent },
  { path: 'tricounts/:id/balance', component: BalanceComponent },
  { path: 'tricounts/:id/add_operation', component: AddOperationComponent },
  { path: 'tricounts/:id/edit_operation/:opId', component: AddOperationComponent },
  { path: '', redirectTo: 'login', pathMatch: 'full' },
];

