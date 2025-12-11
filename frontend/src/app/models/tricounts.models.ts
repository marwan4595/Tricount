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

export interface ParticipantDto {
  id: number;
  email: string;
  full_name: string;
  iban: string | null;
  role: string;
}

export interface TricountDto {
  id: number;
  title: string;
  description: string | null;
  created_at: string;
  creator: number;
  participants: ParticipantDto[];
  operations: OperationDto[];
}

export interface SaveTricountRequest {
  id: number;                // 0 = création
  title: string;
  description: string | null;
  participants: number[];    // tableau d'id utilisateurs
}

