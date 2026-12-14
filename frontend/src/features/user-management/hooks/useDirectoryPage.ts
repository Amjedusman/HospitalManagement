import { useSearchParams } from 'react-router-dom'

export function useDirectoryPage() {
  const [params, setParams] = useSearchParams()
  const search = params.get('search') ?? ''
  const rawPage = Number(params.get('page') ?? '1')
  const page = Number.isInteger(rawPage) && rawPage >= 1 && rawPage <= 85_899_345 ? rawPage : 1

  function setSearch(value: string) {
    const term = value.trim()
    setParams(term ? { search: term } : {})
  }

  function setPage(next: number) {
    const replacement = new URLSearchParams()
    if (search) replacement.set('search', search)
    if (next > 1) replacement.set('page', String(next))
    setParams(replacement)
  }

  return { search, page, setSearch, setPage }
}
