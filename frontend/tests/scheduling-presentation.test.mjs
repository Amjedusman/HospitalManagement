import test from 'node:test'
import assert from 'node:assert/strict'
import { statusPollDelay } from '../src/features/appointment-requests/hooks/statusPolling.ts'
import { triagePresentation } from '../src/features/appointment-requests/components/triage/triagePresentation.ts'

test('polls pending triaged requests and stops at terminal state or budget', () => {
  const pending = { status: 'Triaged', urgencyBand: 'Urgent', proposalPending: true }
  assert.equal(statusPollDelay(pending, 0, 0, 0), 8000)
  assert.equal(statusPollDelay(pending, 60000, 7, 0), false)
  assert.equal(statusPollDelay(pending, 50000, 8, 0), false)
  assert.equal(statusPollDelay(pending, 50000, 7, 2), false)
  assert.equal(statusPollDelay({ ...pending, status: 'Referred' }, 0, 0, 0), false)
  assert.equal(statusPollDelay({ ...pending, status: 'ProposalSent' }, 0, 0, 0), false)
})

test('both emergency outcomes display immediate 112 guidance', () => {
  for (const triageOutcome of ['EmergencyReferral', 'ReferToClinicalStaff']) {
    const status = { status: 'Referred', urgencyBand: 'Emergency', triageOutcome }
    assert.equal(triagePresentation(status).emergency, true)
    assert.match(triagePresentation(status).guidance, /112/)
    assert.equal(statusPollDelay(status, 0, 0, 0), false)
  }
})
