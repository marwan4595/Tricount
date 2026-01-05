import { UserDto } from "./user.models";

export interface RepartitionDto {
  user: number;
  weight: number;
}

export interface OperationDto {
  id: number;
  title: string;
  amount: number;
  operation_date: string;
  initiator: number;
  created_at: string;
  repartitions: RepartitionDto[];
}


export interface TricountDto {
  id: number;
  title: string;
  description: string | null;
  created_at: string;
  creator: number;
  participants: UserDto[];
  operations: OperationDto[];
}

export interface SaveTricountRequest {
  id: number;                // 0 = création
  title: string;
  description: string | null;
  participants: number[];    // tableau d'id utilisateurs
}

export interface TricountBalanceDto {
  user: number;
  paid: number;
  due: number;
  balance: number;
}

export interface SaveOperationRepartitionRequest {
  user: number;
  weight: number;
}

export interface SaveOperationRequest {
  id: number;              // 0 = création
  tricount_id: number;
  title: string;
  amount: number;
  operation_date: string;  // format "YYYY-MM-DD"
  initiator: number;
  repartitions: SaveOperationRepartitionRequest[];
}



