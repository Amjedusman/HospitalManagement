import type { FormEvent } from 'react'
import { errorNotice, field, secondaryButton } from '@/components/uiClasses'

export function DirectorySearch({ search, onSearch }: { search: string; onSearch: (search: string) => void }) {
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onSearch(String(new FormData(event.currentTarget).get('search') ?? ''))
  }
  return (
    <form className="flex flex-wrap items-end gap-2 [&_label]:grid [&_label]:min-w-0 [&_label]:flex-[1_1_16rem] [&_label]:gap-1 [&_label]:text-sm [&_label]:font-medium" onSubmit={submit} role="search">
      <label>Search by name or email
        <input className={field} key={search} name="search" type="search" defaultValue={search} maxLength={100} />
      </label>
      <button className={secondaryButton} type="submit">Search</button>
      {search && <button className={secondaryButton} onClick={() => onSearch('')} type="button">Clear</button>}
    </form>
  )
}

export function DirectoryPagination({ page, hasMore, onPage, label = 'Directory pagination' }: {
  page: number; hasMore: boolean; onPage: (page: number) => void; label?: string
}) {
  return (
    <nav aria-label={label} className="flex flex-wrap items-center justify-end gap-3 text-sm text-muted">
      <button className={secondaryButton} type="button" disabled={page <= 1} onClick={() => onPage(page - 1)}>
        Previous
      </button>
      <span aria-live="polite">Page {page}</span>
      <button className={secondaryButton} type="button" disabled={!hasMore} onClick={() => onPage(page + 1)}>
        Next
      </button>
    </nav>
  )
}

export function DirectoryError({ retry }: { retry: () => void }) {
  return (
    <div className={errorNotice} role="alert">
      <p>The directory could not be loaded.</p>
      <button className={secondaryButton} type="button" onClick={retry}>Retry</button>
    </div>
  )
}
