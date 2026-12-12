
const apiBaseUrl = import.meta.env.VITE_API_BASE_URL?.trim()

if (!apiBaseUrl) {
  throw new Error(
    'VITE_API_BASE_URL is missing. Check your frontend .env file.',
  )
}

try {
  new URL(apiBaseUrl)
} catch {
  throw new Error(
    `Invalid VITE_API_BASE_URL: "${apiBaseUrl}". Provide a valid URL.`,
  )
}

export const env = {
  apiBaseUrl: apiBaseUrl.replace(/\/+$/, ''),
} as const
