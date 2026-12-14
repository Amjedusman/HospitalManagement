interface StatusSnapshot {
  status: string
  patientStage?: string | null
  urgencyBand?: string | null
  proposalPending?: boolean
  proposalDiagnostic?: string | null
}

export function statusPollDelay(status: StatusSnapshot | undefined, elapsedMs: number,
  automaticReads: number, consecutiveErrors: number): number | false {
  if (!status || elapsedMs + 8_000 > 60_000 || automaticReads >= 8 || consecutiveErrors >= 2 ||
      status.urgencyBand === 'Emergency' || status.status === 'Referred' || status.proposalDiagnostic)
    return false

  return status.status === 'Submitted' || status.status === 'UnderValidation' ||
    (status.status === 'AwaitingTriage' && status.patientStage === 'UnderTriage') ||
    (status.status === 'Triaged' && status.proposalPending)
    ? 8_000 : false
}
