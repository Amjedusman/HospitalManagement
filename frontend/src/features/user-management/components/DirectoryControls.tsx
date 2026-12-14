import type { FormEvent } from 'react'
import styles from '../UserManagement.module.scss'

export function DirectorySearch({ search, onSearch }: { search: string; onSearch: (search: string) => void }) {
  function submit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault()
    onSearch(String(new FormData(event.currentTarget).get('search') ?? ''))
  }
  return (
    <form className={styles.search} onSubmit={submit} role="search">
      <label>Search by name or email
        <input key={search} name="search" type="search" defaultValue={search} maxLength={100} />
      </label>
      <button className={styles.secondary} type="submit">Search</button>
      {search && <button className={styles.secondary} onClick={() => onSearch('')} type="button">Clear</button>}
    </form>
  )
}

export function DirectoryPagination({ page, hasMore, onPage }: {
  page: number; hasMore: boolean; onPage: (page: number) => void
}) {
  return (
    <nav aria-label="Directory pagination" className={styles.pagination}>
      <button className={styles.secondary} type="button" disabled={page <= 1} onClick={() => onPage(page - 1)}>
        Previous
      </button>
      <span aria-live="polite">Page {page}</span>
      <button className={styles.secondary} type="button" disabled={!hasMore} onClick={() => onPage(page + 1)}>
        Next
      </button>
    </nav>
  )
}

export function DirectoryError({ retry }: { retry: () => void }) {
  return (
    <div className={styles.error} role="alert">
      <p>The directory could not be loaded.</p>
      <button className={styles.secondary} type="button" onClick={retry}>Retry</button>
    </div>
  )
}
