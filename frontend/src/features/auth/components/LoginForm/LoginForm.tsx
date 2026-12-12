
import { useState, type FormEvent } from 'react'

import styles from './LoginForm.module.scss'

interface LoginFormProps {
  onSubmit: (email: string, password: string) => Promise<void>
  isSubmitting: boolean
  error: string | null
  onInputChange: () => void
}

export default function LoginForm({
  onSubmit,
  isSubmitting,
  error,
  onInputChange,
}: LoginFormProps) {
  const [email, setEmail] = useState('')
  const [password, setPassword] = useState('')
  const [showPassword, setShowPassword] = useState(false)

  const handleSubmit = async (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault()

    await onSubmit(email.trim(), password)
  }

  return (
    <form className={styles.form} onSubmit={handleSubmit}>
      <div className={styles.field}>
        <label htmlFor="email">Email address</label>

        <input
          id="email"
          name="email"
          type="email"
          placeholder="admin@example.com"
          autoComplete="username"
          value={email}
          onChange={(event) => {
            setEmail(event.target.value)
            onInputChange()
          }}
          required
          disabled={isSubmitting}
        />
      </div>

      <div className={styles.field}>
        <label htmlFor="password">Password</label>

        <div className={styles.passwordWrapper}>
          <input
            id="password"
            name="password"
            type={showPassword ? 'text' : 'password'}
            placeholder="Enter your password"
            autoComplete="current-password"
            value={password}
            onChange={(event) => {
              setPassword(event.target.value)
              onInputChange()
            }}
            required
            disabled={isSubmitting}
          />

          <button
            type="button"
            className={styles.passwordToggle}
            onClick={() => setShowPassword((previous) => !previous)}
            disabled={isSubmitting}
            aria-label={showPassword ? 'Hide password' : 'Show password'}
          >
            {showPassword ? 'Hide' : 'Show'}
          </button>
        </div>
      </div>

      {error && (
        <div className={styles.error} role="alert">
          {error}
        </div>
      )}

      <button
        type="submit"
        className={styles.submitButton}
        disabled={isSubmitting || !email.trim() || !password}
      >
        {isSubmitting ? (
          <>
            <span className={styles.spinner} />
            Signing in...
          </>
        ) : (
          'Sign in'
        )}
      </button>
    </form>
  )
}
