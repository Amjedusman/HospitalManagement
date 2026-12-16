import { useCallback, useEffect, useId, useRef, useState, type KeyboardEvent } from 'react'
import { useInfiniteQuery, useQueryClient } from '@tanstack/react-query'
import {
  appointmentRequestService, appointmentRequestsKey,
  type CatalogueCategory, type CatalogueChoice,
} from '../services/appointmentRequestService'
import { X } from 'lucide-react'
import { field, secondaryButton } from '@/components/uiClasses'

interface Props {
  accountId: string
  category: CatalogueCategory
  label: string
  selected: CatalogueChoice[]
  onOptionsChange: (options: CatalogueChoice[]) => void
  otherText: string | null
  onOtherChange: (text: string | null) => void
  maxLength: number
  single?: boolean
}

const searchDelayMs = 250

export default function ClinicalCataloguePicker({
  accountId, category, label, selected, onOptionsChange, otherText, onOtherChange, maxLength, single,
}: Props) {
  const id = useId()
  const listId = id + '-options'
  const pickerRef = useRef<HTMLFieldSetElement>(null)
  const inputRef = useRef<HTMLInputElement>(null)
  const popupRef = useRef<HTMLDivElement>(null)
  const pointerInside = useRef(false)
  const queryClient = useQueryClient()
  const [input, setInput] = useState('')
  const [debouncedSearch, setDebouncedSearch] = useState('')
  const [open, setOpen] = useState(false)
  const [highlightedId, setHighlightedId] = useState<string | null>(null)
  const [announcement, setAnnouncement] = useState('')

  const search = input.trim()
  const searchReady = search === '' || search === debouncedSearch
  const options = useInfiniteQuery({
    queryKey: [...appointmentRequestsKey(accountId), 'catalogues', category, search],
    queryFn: ({ pageParam, signal }) => appointmentRequestService.catalogue(accountId, category, search, pageParam, signal),
    initialPageParam: 1,
    getNextPageParam: (lastPage) => lastPage.hasMore ? lastPage.page + 1 : undefined,
    enabled: open && searchReady,
    retry: false,
  })

  useEffect(() => {
    if (!open || searchReady) return
    const timer = window.setTimeout(() => setDebouncedSearch(search), searchDelayMs)
    return () => window.clearTimeout(timer)
  }, [open, search, searchReady])

  const close = useCallback(() => {
    setOpen(false)
    setHighlightedId(null)
    void queryClient.cancelQueries({
      queryKey: [...appointmentRequestsKey(accountId), 'catalogues', category, search],
      exact: true,
    })
  }, [accountId, category, queryClient, search])

  useEffect(() => {
    if (!open) return

    function onPointerDown(event: PointerEvent) {
      pointerInside.current = event.target instanceof Node && (pickerRef.current?.contains(event.target) ?? false)
      if (!pointerInside.current) close()
    }

    function endPointer() {
      pointerInside.current = false
    }

    document.addEventListener('pointerdown', onPointerDown, true)
    document.addEventListener('pointerup', endPointer, true)
    document.addEventListener('pointercancel', endPointer, true)
    return () => {
      document.removeEventListener('pointerdown', onPointerDown, true)
      document.removeEventListener('pointerup', endPointer, true)
      document.removeEventListener('pointercancel', endPointer, true)
      endPointer()
    }
  }, [close, open])

  const loaded = new Map<string, CatalogueChoice>()
  if (searchReady) {
    for (const page of options.data?.pages ?? []) {
      for (const item of page.items) loaded.set(item.id, { id: item.id, name: item.name })
    }
  }
  const selectedIds = new Set(selected.map((item) => item.id))
  const results = [...loaded.values()].filter((item) => !selectedIds.has(item.id))
  const highlightedIndex = results.findIndex((item) => item.id === highlightedId)
  const activeOptionId = open && highlightedIndex >= 0 ? listId + '-' + highlightedId : undefined
  const loading = !searchReady || options.isPending
  const initialError = searchReady && options.isError && !options.data
  const pagingError = searchReady && options.isFetchNextPageError
  const backgroundError = searchReady && options.isRefetchError && !pagingError

  useEffect(() => {
    if (activeOptionId) document.getElementById(activeOptionId)?.scrollIntoView({ block: 'nearest', inline: 'nearest' })
  }, [activeOptionId])

  function choose(choice: CatalogueChoice) {
    if (selectedIds.has(choice.id) || inputRef.current?.matches(':disabled')) return

    setAnnouncement('Selected ' + choice.name)
    setHighlightedId(null)
    onOptionsChange(single ? [choice] : [...selected, choice])
    inputRef.current?.focus()
    if (single) {
      close()
      setInput('')
      setDebouncedSearch('')
    }
  }

  function remove(choice: CatalogueChoice, button: HTMLButtonElement) {
    const nextButton = button.parentElement?.nextElementSibling?.querySelector('button')
    const previousButton = button.parentElement?.previousElementSibling?.querySelector('button')
    const focusTarget = nextButton ?? previousButton ?? inputRef.current
    focusTarget?.focus()
    onOptionsChange(selected.filter((item) => item.id !== choice.id))
    setAnnouncement('Removed ' + choice.name)
  }

  function handleInputKey(event: KeyboardEvent<HTMLInputElement>) {
    if (event.nativeEvent.isComposing) return

    if (event.key === 'Enter') {
      event.preventDefault()
      if (open && highlightedIndex >= 0) choose(results[highlightedIndex])
      return
    }

    if (event.key !== 'ArrowDown' && event.key !== 'ArrowUp') return
    event.preventDefault()
    setOpen(true)
    if (!results.length) return

    const nextIndex = event.key === 'ArrowDown'
      ? Math.min(highlightedIndex + 1, results.length - 1)
      : highlightedIndex < 0 ? results.length - 1 : Math.max(highlightedIndex - 1, 0)
    const nextId = results[nextIndex].id
    setHighlightedId(nextId)
  }

  function loadMore() {
    if (options.isFetching || !options.hasNextPage) return

    inputRef.current?.focus()
    void options.fetchNextPage({ cancelRefetch: false })
  }

  function retrySearch() {
    inputRef.current?.focus()
    void options.refetch()
  }

  return (
    <fieldset className="grid min-w-0 gap-2.5 rounded-lg border border-line p-3" ref={pickerRef}
      onBlur={(event) => {
        const target = event.relatedTarget
        if (open && !event.currentTarget.contains(target) && (target || !pointerInside.current)) close()
      }}
      onKeyDown={(event) => {
        if (open && event.key === 'Escape' && !event.nativeEvent.isComposing) {
          event.preventDefault()
          event.stopPropagation()
          if (event.target instanceof Node && popupRef.current?.contains(event.target)) inputRef.current?.focus()
          close()
        }
      }}>
      <label htmlFor={id + '-search'}>{label}</label>
      <div className="relative min-w-0">
        <input className={field} ref={inputRef} id={id + '-search'} type="text" maxLength={100}
          role="combobox" aria-autocomplete="list" aria-expanded={open}
          aria-controls={open ? listId : undefined} aria-activedescendant={activeOptionId}
          autoComplete="off" value={input}
          onFocus={() => setOpen(true)}
          onChange={(event) => {
            const value = event.target.value
            if (value.trim() !== search) {
              setHighlightedId(null)
              setDebouncedSearch('')
            }
            setInput(value)
            setOpen(true)
          }}
          onKeyDown={handleInputKey} />

        {open && (
          <div ref={popupRef} className="rounded-b-lg border border-t-0 border-line bg-white shadow-sm">
            <ul id={listId} role="listbox" aria-label={label + ' options'}
              aria-multiselectable={single ? undefined : true} aria-busy={loading}
              className="max-h-56 overflow-y-auto overscroll-contain [&_li]:cursor-pointer [&_li]:wrap-anywhere [&_li]:px-3 [&_li]:py-2 [&_li:hover]:bg-brand-soft">
              {results.map((choice) => (
                <li key={choice.id} id={listId + '-' + choice.id} role="option" aria-selected={false}
                  className={choice.id === highlightedId ? 'bg-brand-soft font-semibold text-brand-dark' : undefined}
                  onMouseDown={(event) => event.preventDefault()}
                  onClick={() => choose(choice)}>
                  {choice.name}
                </li>
              ))}
            </ul>

            {initialError ? (
              <div className="flex flex-wrap items-center gap-2 border-t border-line px-3 py-2 text-sm text-muted">
                <p role="alert">Catalogue options could not be loaded.</p>
                <button className={secondaryButton} type="button" disabled={options.isFetching} onClick={retrySearch}>Retry</button>
              </div>
            ) : (
              <>
                <p role="status" className={results.length ? 'sr-only' : 'px-3 py-2 text-sm text-muted'}>
                  {loading ? 'Loading options…' : results.length
                    ? results.length + ' options available.'
                    : options.hasNextPage ? 'No unselected options in the loaded results.'
                    : loaded.size ? 'All matching options are selected.'
                    : 'No matching options. You can describe the missing item below.'}
                </p>
                {(options.hasNextPage || backgroundError || pagingError) && (
                  <div className="flex flex-wrap items-center gap-2 border-t border-line px-3 py-2 text-sm text-muted">
                    {pagingError && <p role="alert">More results could not be loaded.</p>}
                    {backgroundError && <p role="alert">Catalogue options could not be refreshed.</p>}
                    {backgroundError && <button className={secondaryButton} type="button" disabled={options.isFetching} onClick={retrySearch}>Retry refresh</button>}
                    {options.hasNextPage && (
                      <button className={secondaryButton} type="button" aria-disabled={options.isFetching} onClick={loadMore}>
                        {options.isFetchingNextPage ? 'Loading more…' : pagingError ? 'Retry loading more' : 'Load more'}
                      </button>
                    )}
                  </div>
                )}
              </>
            )}
          </div>
        )}
      </div>

      {selected.length > 0 && (
        <ul aria-label={label + ' selections'} className="flex flex-wrap gap-2">
          {selected.map((choice) => (
            <li key={choice.id} className="flex min-w-0 max-w-full items-center gap-1 rounded-full bg-brand-soft pl-3">
              <span className="wrap-anywhere text-sm">{choice.name}</span>
              <button className="grid size-11 shrink-0 place-items-center rounded-full hover:bg-white/70"
                type="button" aria-label={'Remove ' + choice.name} onClick={(event) => remove(choice, event.currentTarget)}>
                <X size={17} aria-hidden="true" />
              </button>
            </li>
          ))}
        </ul>
      )}
      <p role="status" className="sr-only">{announcement}</p>
      <label htmlFor={id + '-other'}>{single ? 'Other (instead of a catalogue option)' : 'Other (optional description)'}</label>
      <textarea className={field + ' min-h-20 resize-y'} id={id + '-other'} maxLength={maxLength} value={otherText ?? ''}
        onChange={(event) => onOtherChange(event.target.value || null)} />
    </fieldset>
  )
}
