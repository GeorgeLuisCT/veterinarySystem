import { AccountMovementResponse } from "./treasury-account";

export interface ExpenseRequest {
  treasuryAccountId: string;
  description: string;
  amount: number;
  occurredAt?: string;
}

export interface TransferRequest {
  sourceAccountId: string;
  targetAccountId: string;
  amount: number;
  description?: string;
  occurredAt?: string;
}

export interface TransferResponse {
  sourceMovement: AccountMovementResponse;
  destinationMovement: AccountMovementResponse;
}
