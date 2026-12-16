
import { useState, type FormEvent } from 'react'

import { Eye, EyeOff, LoaderCircle } from 'lucide-react'
import { errorNotice, field, primaryButton } from '@/components/uiClasses'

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
    <form className="grid gap-5" onSubmit={handleSubmit} aria-busy={isSubmitting}>
      <div className="grid gap-2">
        <label className="text-sm font-semibold" htmlFor="email">Email address</label>

        <input
          id="email"
          name="email"
          type="email"
          className={field}
          placeholder="you@example.com"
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

      <div className="grid gap-2">
        <label className="text-sm font-semibold" htmlFor="password">Password</label>

        <div className="relative">
          <input
            id="password"
            name="password"
            type={showPassword ? 'text' : 'password'}
            className={field + ' pr-12'}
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
            className="absolute inset-y-0 right-0 grid w-11 place-items-center rounded-lg text-brand hover:bg-brand-soft disabled:opacity-60"
            onClick={() => setShowPassword((previous) => !previous)}
            disabled={isSubmitting}
            aria-label={showPassword ? 'Hide password' : 'Show password'}
          >
            {showPassword ? <EyeOff size={19} aria-hidden="true" /> : <Eye size={19} aria-hidden="true" />}
          </button>
        </div>
      </div>

      {error && (
        <div className={errorNotice} role="alert">
          {error}
        </div>
      )}

      <button
        type="submit"
        className={primaryButton + ' w-full'}
        disabled={isSubmitting || !email.trim() || !password}
      >
        {isSubmitting ? (
          <>
            <LoaderCircle size={18} className="motion-safe:animate-spin" aria-hidden="true" />
            Signing in…
          </>
        ) : (
          'Sign in'
        )}
      </button>
    </form>
  )
}
