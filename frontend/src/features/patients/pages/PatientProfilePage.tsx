import { useEffect, useRef, useState, useSyncExternalStore } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { Link } from 'react-router-dom'

import { useAuth } from '@/features/auth/hooks/useAuth'
import { accessTokenStore } from '@/features/auth/services/accessTokenStore'
import type { ApiError } from '@/services/api/apiClient'
import PatientProfileForm from '../components/PatientProfileForm'
import { patientProfileService, type PatientProfile } from '../services/patientProfileService'
import styles from './PatientProfile.module.scss'

function ProfileDetails({ profile }: { profile: PatientProfile }) {
  const { demographics, contactInformation, emergencyContact } = profile
  const { address } = contactInformation

  return (
    <div className={styles.content}>
      <section>
        <h2>Personal information</h2>
        <dl className={styles.grid}>
          <div><dt>Name</dt><dd>{demographics.firstName} {demographics.lastName}</dd></div>
          <div><dt>Date of birth</dt><dd>{demographics.dateOfBirth}</dd></div>
        </dl>
      </section>
      <section>
        <h2>Contact information</h2>
        <dl className={styles.grid}>
          <div><dt>Healthcare contact email</dt><dd>{contactInformation.email}</dd></div>
          <div><dt>Phone number</dt><dd>{contactInformation.phoneNumber}</dd></div>
        </dl>
      </section>
      <section>
        <h2>Address</h2>
        {address ? (
          <p>{[address.street, address.city, address.state, address.postalCode, address.country]
            .filter(Boolean).join(', ')}</p>
        ) : <p>No address on file.</p>}
      </section>
      <section>
        <h2>Emergency contact</h2>
        {emergencyContact ? (
          <dl className={styles.grid}>
            <div><dt>Name</dt><dd>{emergencyContact.name}</dd></div>
            <div><dt>Relationship</dt><dd>{emergencyContact.relationship}</dd></div>
            <div><dt>Phone number</dt><dd>{emergencyContact.phoneNumber}</dd></div>
          </dl>
        ) : <p>No emergency contact on file.</p>}
      </section>
    </div>
  )
}

function AccountProfile({ accountId }: { accountId: string }) {
  const queryClient = useQueryClient()
  const queryKey = ['patient-profile', accountId] as const
  const [editing, setEditing] = useState(false)
  const [saved, setSaved] = useState(false)
  const saveRequest = useRef<AbortController | null>(null)
  const profile = useQuery<PatientProfile, ApiError>({
    queryKey,
    queryFn: ({ signal }) => patientProfileService.get(accountId, signal),
    gcTime: 0,
    retry: false,
  })
  const update = useMutation<PatientProfile, ApiError, { draft: PatientProfile; signal: AbortSignal }>({
    mutationFn: ({ draft, signal }) => patientProfileService.update(accountId, draft, signal),
    gcTime: 0,
    onSuccess: async (persisted, { signal }) => {
      await queryClient.cancelQueries({ queryKey, exact: true })
      if (signal.aborted || accessTokenStore.getAccountId() !== accountId) return

      queryClient.setQueryData(queryKey, persisted)
      setEditing(false)
      setSaved(true)
    },
  })

  useEffect(() => () => saveRequest.current?.abort(), [])

  const saveProfile = (draft: PatientProfile) => {
    const controller = new AbortController()
    saveRequest.current = controller
    update.mutate({ draft, signal: controller.signal })
  }

  if (profile.isPending) return <p role="status">Loading profile…</p>

  if (!profile.data) {
    return (
      <div className={styles.content}>
        <p className={styles.error} role="alert">{profile.error?.message || 'Unable to load your profile.'}</p>
        <button type="button" disabled={profile.isFetching} onClick={() => void profile.refetch()}>
          {profile.isFetching ? 'Retrying…' : 'Try again'}
        </button>
      </div>
    )
  }

  if (editing) {
    return (
      <PatientProfileForm
        profile={profile.data}
        saving={update.isPending}
        error={update.error}
        onSave={saveProfile}
        onCancel={() => setEditing(false)}
      />
    )
  }

  return (
    <>
      {saved && <p className={styles.success} role="status">Your profile was saved.</p>}
      <ProfileDetails profile={profile.data} />
      <button className={styles.primary} type="button" onClick={() => {
        update.reset()
        setSaved(false)
        setEditing(true)
      }}>
        Edit profile
      </button>
    </>
  )
}

export default function PatientProfilePage() {
  const { user } = useAuth()
  const accountId = useSyncExternalStore(accessTokenStore.subscribe, accessTokenStore.getAccountId)

  return (
    <section className={styles.profile}>
      <header>
        <Link to="/patient/dashboard">Back to patient dashboard</Link>
        <h1>My profile</h1>
      </header>
      {accountId && accountId === user?.userId
        ? <AccountProfile key={accountId} accountId={accountId} />
        : <p role="alert">Your session changed. Sign out and sign back in to view your profile.</p>}
    </section>
  )
}
