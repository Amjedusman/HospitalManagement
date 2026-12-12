
let accessToken: string | null = null
let accountId: string | null = null

const listeners = new Set<() => void>()

export const accessTokenStore = {
  get: (): string | null => accessToken,
  getAccountId: (): string | null => accountId,

  set: (token: string, userId: string): void => {
    accessToken = token
    accountId = userId
    listeners.forEach((listener) => listener())
  },

  clear: (): void => {
    accessToken = null
    accountId = null
    listeners.forEach((listener) => listener())
  },

  subscribe: (listener: () => void): (() => void) => {
    listeners.add(listener)

    return () => {
      listeners.delete(listener)
    }
  },
}
