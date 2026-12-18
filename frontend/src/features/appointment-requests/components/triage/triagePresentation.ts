import type { AppointmentRequestStatus } from '../../services/appointmentRequestService'

export function lifecycleLabel(status: string): string {
  switch (status) {
    case 'Draft': return 'Draft'
    case 'Submitted':
    case 'UnderValidation':
    case 'AwaitingTriage': return 'Submitted'
    case 'PendingManualTriage': return 'Pending'
    case 'Triaged': return 'Triage complete'
    case 'Referred': return 'Referred to Clinical Staff'
    case 'ProposalSent': return 'Proposal sent'
    case 'Accepted': return 'Proposal accepted'
    case 'ValidationFailed': return 'Request could not be validated'
    case 'Rejected': return 'Rejected'
    case 'Cancelled': return 'Cancelled'
    case 'Expired': return 'Expired'
    default: return 'Status unavailable'
  }
}

export function triagePresentation(current: AppointmentRequestStatus) {
  const { status, patientStage, urgencyBand, triageOutcome, triageMessage, emergencyGuidance } = current
  if (urgencyBand === 'Emergency' || triageOutcome === 'EmergencyReferral') {
    return {
      title: 'Emergency',
      message: triageOutcome === 'EmergencyReferral' ? 'Emergency referral' : 'Referred to Clinical Staff',
      emergency: true,
      guidance: 'Emergency detected. Do not wait for an appointment. Please seek immediate emergency medical assistance or call 112 now.',
      additionalGuidance: triageOutcome === 'EmergencyReferral' ? emergencyGuidance?.trim() : undefined,
    }
  }

  if (current.appointment) {
    switch (current.appointment.status) {
      case 'Cancelled': return { title: 'Cancelled' }
      case 'Completed': return { title: 'Completed' }
      case 'NoShow': return { title: 'No-show' }
      case 'Scheduled': return { title: 'Scheduled' }
    }
  }

  switch (patientStage) {
    case 'AppointmentCancelled': return { title: 'Cancelled' }
    case 'AppointmentConfirmed': return { title: 'Appointment Confirmed' }
    case 'AnotherSlotRequested': return {
      title: 'Another slot requested', message: 'No replacement slot is available yet.',
    }
    case 'AppointmentProposalExpired': return { title: 'Appointment proposal expired' }
    case 'AppointmentProposalAvailable': return {
      title: 'Appointment Proposal Available', message: 'An appointment proposal is available for your request.',
    }
    case 'Submitted': return {
      title: 'Submitted', message: 'Your appointment request has been submitted successfully.',
    }
    case 'UnderTriage': return {
      title: 'Under Triage', message: 'Your request has been received and is awaiting triage review.',
    }
    case 'Pending': return {
      title: 'Pending', message: 'Your request is still being processed. Please check again later.',
    }
  }

  if (status === 'Triaged' && urgencyBand === 'Routine') {
    return { title: 'Routine', message: 'Your request has been reviewed.' }
  }
  if (status === 'Triaged' && urgencyBand === 'Soon') {
    return { title: 'Soon', message: 'Your request requires an earlier appointment. We will show an appropriate available option.' }
  }
  if (status === 'Referred' && urgencyBand === 'Urgent') {
    return { title: 'Urgent', message: 'Your request requires prompt review by our clinical staff. A member of our team will contact you.' }
  }
  if (status === 'Referred') {
    return {
      title: 'Referred to Clinical Staff',
      message: 'Your request requires review by our clinical staff. A member of our team will contact you.',
    }
  }

  return { title: lifecycleLabel(status), message: status === 'Triaged' ? triageMessage : undefined }
}
