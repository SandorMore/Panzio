import { useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ArrowRight, BedDouble, CircleAlert, Pencil, Plus, Save, Trash2, Users } from 'lucide-react'
import api, { getApiError } from '../../lib/api'
import { formatDate, formatPrice } from '../../lib/format'
import { InlineError, PageLoader, StatusPill } from '../../components/Ui'
import type { Booking, Guest, PagedResult, Review, Room, RoomType } from '../../types'

interface AdminUser {
  id: number
  email: string
  phoneNumber: string | null
  guestId: number | null
  roles: string[]
  isLockedOut: boolean
}

const pageRequest = { page: 1, pageSize: 100 }

function AdminHeading({ eyebrow, title, action }: { eyebrow: string; title: string; action?: React.ReactNode }) {
  return <div className="admin-page-heading"><div><span className="eyebrow">{eyebrow}</span><h1>{title}</h1></div>{action}</div>
}

function RequestError({ error, clear }: { error: string; clear: () => void }) {
  return <div className="admin-request-error" role="alert"><CircleAlert size={16} /><span>{error}</span><button type="button" onClick={clear} aria-label="Hiba bezárása">×</button></div>
}

export function AdminBookingsPage() {
  const queryClient = useQueryClient()
  const [requestError, setRequestError] = useState('')
  const query = useQuery({
    queryKey: ['admin-bookings'],
    queryFn: async () => (await api.get<PagedResult<Booking>>('/bookings', { params: { ...pageRequest, sortBy: 'checkInDate', sortDescending: true } })).data,
  })
  const mutation = useMutation({
    mutationFn: async ({ bookingId, status }: { bookingId: number; status: string }) => api.patch(`/bookings/${bookingId}/status`, { status }),
    onSuccess: () => { setRequestError(''); queryClient.invalidateQueries({ queryKey: ['admin-bookings'] }); queryClient.invalidateQueries({ queryKey: ['admin-dashboard-bookings'] }) },
    onError: (error) => setRequestError(getApiError(error, 'Nem sikerült módosítani a foglalás állapotát.')),
  })
  const nextStatus: Record<string, Array<{ value: string; label: string }>> = {
    Pending: [{ value: 'Confirmed', label: 'Visszaigazolás' }, { value: 'Cancelled', label: 'Lemondás' }],
    Confirmed: [{ value: 'CheckedIn', label: 'Bejelentkeztetés' }, { value: 'Cancelled', label: 'Lemondás' }],
    CheckedIn: [{ value: 'CheckedOut', label: 'Lezárás' }],
  }

  return (
    <div className="admin-resource-page">
      <AdminHeading eyebrow="Vendégélmény" title="Foglalások" />
      {requestError && <RequestError error={requestError} clear={() => setRequestError('')} />}
      <div className="admin-panel resource-panel">
        <div className="resource-panel-heading"><div><span className="eyebrow">Minden érkezés és pihenés</span><h2>Foglalási lista <span>{query.data?.totalCount ?? ''}</span></h2></div><span className="resource-filter">Legutóbb érkezők elöl <ArrowRight size={14} /></span></div>
        {query.isLoading ? <PageLoader label="Foglalások betöltése…" /> : query.error ? <InlineError message={getApiError(query.error, 'Nem sikerült betölteni a foglalásokat.')} /> : (
          <div className="table-scroll"><table className="admin-table"><thead><tr><th>Vendég</th><th>Szoba</th><th>Érkezés – távozás</th><th>Vendégek</th><th>Végösszeg</th><th>Állapot</th><th>Művelet</th></tr></thead><tbody>
            {(query.data?.items ?? []).map((booking) => (
              <tr key={booking.id}>
                <td><span className="table-primary">{booking.guestName}</span><small className="table-secondary">#{booking.id}</small></td>
                <td><span className="table-primary">{booking.roomTypeName}</span><small className="table-secondary">Szoba {booking.roomNumber}</small></td>
                <td><span className="table-primary">{formatDate(booking.checkInDate)} – {formatDate(booking.checkOutDate)}</span></td>
                <td>{booking.numberOfGuests} fő</td><td className="table-price">{formatPrice(booking.totalPrice)}</td>
                <td><StatusPill status={booking.status} /></td>
                <td>{nextStatus[booking.status]?.length ? (
                  <select className="table-action-select" aria-label={`${booking.guestName} foglalásának módosítása`} value="" disabled={mutation.isPending} onChange={(event) => {
                    if (event.target.value) mutation.mutate({ bookingId: booking.id, status: event.target.value })
                    event.target.value = ''
                  }}><option value="">Módosítás…</option>{nextStatus[booking.status].map((status) => <option value={status.value} key={status.value}>{status.label}</option>)}</select>
                ) : <span className="table-muted">—</span>}</td>
              </tr>
            ))}
          </tbody></table></div>
        )}
      </div>
    </div>
  )
}

interface RoomDraft {
  number: string
  floor: string
  roomTypeId: string
  isActive: boolean
}

export function AdminRoomsPage() {
  const queryClient = useQueryClient()
  const [roomDraft, setRoomDraft] = useState<RoomDraft | null>(null)
  const [editingRoom, setEditingRoom] = useState<number | null>(null)
  const [typeName, setTypeName] = useState('')
  const [typeCapacity, setTypeCapacity] = useState('2')
  const [typePrice, setTypePrice] = useState('')
  const [typeDescription, setTypeDescription] = useState('')
  const [requestError, setRequestError] = useState('')

  const roomsQuery = useQuery({ queryKey: ['admin-rooms'], queryFn: async () => (await api.get<PagedResult<Room>>('/rooms', { params: pageRequest })).data })
  const typesQuery = useQuery({ queryKey: ['roomTypes'], queryFn: async () => (await api.get<RoomType[]>('/roomtypes')).data })
  const refresh = () => {
    queryClient.invalidateQueries({ queryKey: ['admin-rooms'] })
    queryClient.invalidateQueries({ queryKey: ['roomTypes'] })
  }
  const saveRoom = useMutation({
    mutationFn: async (draft: RoomDraft) => {
      const payload = { number: Number(draft.number), floor: Number(draft.floor), roomTypeId: Number(draft.roomTypeId), isActive: draft.isActive }
      if (editingRoom) return api.put(`/rooms/${editingRoom}`, payload)
      return api.post('/rooms', payload)
    },
    onSuccess: () => { setRoomDraft(null); setEditingRoom(null); setRequestError(''); refresh() },
    onError: (error) => setRequestError(getApiError(error, 'Nem sikerült menteni a szobát.')),
  })
  const deleteRoom = useMutation({
    mutationFn: async (id: number) => api.delete(`/rooms/${id}`),
    onSuccess: () => { setRequestError(''); refresh() },
    onError: (error) => setRequestError(getApiError(error, 'A szoba nem törölhető. Lehet, hogy foglalás kapcsolódik hozzá.')),
  })
  const saveType = useMutation({
    mutationFn: async () => api.post('/roomtypes', { name: typeName.trim(), capacity: Number(typeCapacity), pricePerNight: Number(typePrice), description: typeDescription.trim() || null }),
    onSuccess: () => { setTypeName(''); setTypeCapacity('2'); setTypePrice(''); setTypeDescription(''); setRequestError(''); refresh() },
    onError: (error) => setRequestError(getApiError(error, 'Nem sikerült létrehozni a szobatípust.')),
  })
  const deleteType = useMutation({
    mutationFn: async (id: number) => api.delete(`/roomtypes/${id}`),
    onSuccess: refresh,
    onError: (error) => setRequestError(getApiError(error, 'A szobatípus nem törölhető, mert szobák vagy foglalások tartozhatnak hozzá.')),
  })

  const startRoom = (room?: Room) => {
    setEditingRoom(room?.id ?? null)
    setRoomDraft(room
      ? { number: String(room.number), floor: String(room.floor), roomTypeId: String(room.roomTypeId), isActive: room.isActive }
      : { number: '', floor: '0', roomTypeId: String(typesQuery.data?.[0]?.id ?? ''), isActive: true })
  }
  const setDraftField = (field: keyof RoomDraft, value: string | boolean) => setRoomDraft((draft) => draft ? { ...draft, [field]: value } : draft)

  return (
    <div className="admin-resource-page">
      <AdminHeading eyebrow="Terek és pihenőhelyek" title="Szobák" action={<button type="button" className="button button-green button-small" onClick={() => startRoom()}><Plus size={15} /> Új szoba</button>} />
      {requestError && <RequestError error={requestError} clear={() => setRequestError('')} />}
      <section className="admin-panel resource-panel">
        <div className="resource-panel-heading"><div><span className="eyebrow">Szállásegységek</span><h2>Szobák kezelése <span>{roomsQuery.data?.totalCount ?? ''}</span></h2></div><BedDouble size={20} className="panel-heading-icon" /></div>
        {roomDraft && (
          <form className="admin-inline-form" onSubmit={(event) => { event.preventDefault(); if (roomDraft.number && roomDraft.roomTypeId) saveRoom.mutate(roomDraft) }}>
            <label><span>Szobaszám</span><input type="number" min="1" value={roomDraft.number} onChange={(event) => setDraftField('number', event.target.value)} required /></label>
            <label><span>Emelet</span><input type="number" value={roomDraft.floor} onChange={(event) => setDraftField('floor', event.target.value)} required /></label>
            <label><span>Szobatípus</span><select value={roomDraft.roomTypeId} onChange={(event) => setDraftField('roomTypeId', event.target.value)} required>{(typesQuery.data ?? []).map((type) => <option key={type.id} value={type.id}>{type.name}</option>)}</select></label>
            <label className="inline-checkbox"><input type="checkbox" checked={roomDraft.isActive} onChange={(event) => setDraftField('isActive', event.target.checked)} /> Aktív</label>
            <div className="inline-form-actions"><button type="submit" className="icon-action save-action" aria-label="Szoba mentése" disabled={saveRoom.isPending}><Save size={16} /></button><button type="button" className="icon-action" aria-label="Mégse" onClick={() => setRoomDraft(null)}>×</button></div>
          </form>
        )}
        {roomsQuery.isLoading ? <PageLoader label="Szobák betöltése…" /> : roomsQuery.error ? <InlineError message={getApiError(roomsQuery.error, 'Nem sikerült betölteni a szobákat.')} /> : (
          <div className="table-scroll"><table className="admin-table"><thead><tr><th>Szoba</th><th>Szobatípus</th><th>Emelet</th><th>Kapacitás</th><th>Ár / éjszaka</th><th>Állapot</th><th></th></tr></thead><tbody>
            {(roomsQuery.data?.items ?? []).map((room) => <tr key={room.id}>
              <td><span className="table-primary">#{room.number}</span></td><td>{room.roomTypeName}</td><td>{room.floor}. emelet</td><td>{room.capacity} fő</td><td className="table-price">{formatPrice(room.pricePerNight)}</td>
              <td><span className={`active-pill ${room.isActive ? 'active' : ''}`}>{room.isActive ? 'Aktív' : 'Inaktív'}</span></td>
              <td className="table-actions"><button type="button" className="icon-action" aria-label={`${room.number}. szoba szerkesztése`} onClick={() => startRoom(room)}><Pencil size={15} /></button><button type="button" className="icon-action delete-action" aria-label={`${room.number}. szoba törlése`} onClick={() => { if (window.confirm(`Törlöd a(z) ${room.number}. szobát?`)) deleteRoom.mutate(room.id) }}><Trash2 size={15} /></button></td>
            </tr>)}
          </tbody></table></div>
        )}
      </section>
      <section className="admin-panel resource-panel room-types-panel">
        <div className="resource-panel-heading"><div><span className="eyebrow">Kategóriák és kapacitások</span><h2>Szobatípusok <span>{typesQuery.data?.length ?? ''}</span></h2></div></div>
        {typesQuery.isLoading ? <PageLoader label="Szobatípusok betöltése…" /> : typesQuery.error ? <InlineError message={getApiError(typesQuery.error, 'Nem sikerült betölteni a szobatípusokat.')} /> : (
          <>
            <div className="room-type-grid">{(typesQuery.data ?? []).map((type) => <article className="room-type-admin-card" key={type.id}><div><span className="room-type-capacity">{type.capacity} <small>fő</small></span><h3>{type.name}</h3></div><span>{formatPrice(type.pricePerNight)} / éj</span><p>{type.description}</p><button className="icon-action delete-action" aria-label={`${type.name} szobatípus törlése`} type="button" onClick={() => { if (window.confirm(`Törlöd a(z) ${type.name} szobatípust?`)) deleteType.mutate(type.id) }}><Trash2 size={15} /></button></article>)}</div>
            <form className="admin-inline-form type-create-form" onSubmit={(event) => { event.preventDefault(); saveType.mutate() }}>
              <label><span>Új szobatípus neve</span><input value={typeName} onChange={(event) => setTypeName(event.target.value)} maxLength={100} required /></label>
              <label><span>Kapacitás</span><input type="number" value={typeCapacity} onChange={(event) => setTypeCapacity(event.target.value)} min="1" max="10" required /></label>
              <label><span>Ár / éjszaka (Ft)</span><input type="number" value={typePrice} onChange={(event) => setTypePrice(event.target.value)} min="1" required /></label>
              <label><span>Leírás</span><input value={typeDescription} onChange={(event) => setTypeDescription(event.target.value)} maxLength={500} /></label>
              <button type="submit" className="button button-dark button-small" disabled={saveType.isPending}><Plus size={14} /> Típus hozzáadása</button>
            </form>
          </>
        )}
      </section>
    </div>
  )
}

interface GuestDraft { name: string; email: string; phoneNumber: string }

export function AdminGuestsPage() {
  const queryClient = useQueryClient()
  const [editId, setEditId] = useState<number | null>(null)
  const [draft, setDraft] = useState<GuestDraft | null>(null)
  const [requestError, setRequestError] = useState('')
  const query = useQuery({ queryKey: ['admin-guests'], queryFn: async () => (await api.get<PagedResult<Guest>>('/guests', { params: pageRequest })).data })
  const mutation = useMutation({
    mutationFn: async ({ id, values }: { id: number; values: GuestDraft }) => api.put(`/guests/${id}`, { ...values, phoneNumber: values.phoneNumber || null }),
    onSuccess: () => { setEditId(null); setDraft(null); setRequestError(''); queryClient.invalidateQueries({ queryKey: ['admin-guests'] }) },
    onError: (error) => setRequestError(getApiError(error, 'Nem sikerült menteni a vendég adatait.')),
  })
  const deleteMutation = useMutation({
    mutationFn: async (id: number) => api.delete(`/guests/${id}`),
    onSuccess: () => { setRequestError(''); queryClient.invalidateQueries({ queryKey: ['admin-guests'] }) },
    onError: (error) => setRequestError(getApiError(error, 'Nem sikerült törölni a vendéget.')),
  })

  return (
    <div className="admin-resource-page">
      <AdminHeading eyebrow="Kisliget közössége" title="Vendégek" />
      {requestError && <RequestError error={requestError} clear={() => setRequestError('')} />}
      <div className="admin-panel resource-panel">
        <div className="resource-panel-heading"><div><span className="eyebrow">Vendégadatok</span><h2>Regisztrált vendégek <span>{query.data?.totalCount ?? ''}</span></h2></div><Users size={20} className="panel-heading-icon" /></div>
        {query.isLoading ? <PageLoader label="Vendégek betöltése…" /> : query.error ? <InlineError message={getApiError(query.error, 'Nem sikerült betölteni a vendégeket.')} /> : (
          <div className="table-scroll"><table className="admin-table"><thead><tr><th>Név</th><th>E-mail</th><th>Telefonszám</th><th>Regisztráció</th><th></th></tr></thead><tbody>
            {(query.data?.items ?? []).map((guest) => editId === guest.id && draft ? (
              <tr key={guest.id} className="guest-edit-row">
                <td><input aria-label="Név" value={draft.name} onChange={(event) => setDraft({ ...draft, name: event.target.value })} /></td>
                <td><input aria-label="E-mail" type="email" value={draft.email} onChange={(event) => setDraft({ ...draft, email: event.target.value })} /></td>
                <td><input aria-label="Telefonszám" value={draft.phoneNumber} onChange={(event) => setDraft({ ...draft, phoneNumber: event.target.value })} /></td>
                <td>{formatDate(guest.registeredAt)}</td>
                <td className="table-actions"><button type="button" className="icon-action save-action" aria-label="Mentés" disabled={mutation.isPending} onClick={() => mutation.mutate({ id: guest.id, values: draft })}><Save size={15} /></button><button type="button" className="icon-action" aria-label="Mégse" onClick={() => { setEditId(null); setDraft(null) }}>×</button></td>
              </tr>
            ) : <tr key={guest.id}>
              <td><span className="table-primary">{guest.name}</span><small className="table-secondary">Vendég #{guest.id}</small></td><td>{guest.email}</td><td>{guest.phoneNumber || '—'}</td><td>{formatDate(guest.registeredAt)}</td>
              <td className="table-actions"><button type="button" className="icon-action" aria-label={`${guest.name} adatainak szerkesztése`} onClick={() => { setEditId(guest.id); setDraft({ name: guest.name, email: guest.email, phoneNumber: guest.phoneNumber ?? '' }) }}><Pencil size={15} /></button><button type="button" className="icon-action delete-action" aria-label={`${guest.name} törlése`} onClick={() => { if (window.confirm(`Törlöd ${guest.name} vendégfiókját?`)) deleteMutation.mutate(guest.id) }}><Trash2 size={15} /></button></td>
            </tr>)}
          </tbody></table></div>
        )}
        <p className="admin-data-warning"><CircleAlert size={15} /> A vendég törlése a hozzá kapcsolt fiókot és foglalásokat is eltávolítja.</p>
      </div>
    </div>
  )
}

export function AdminReviewsPage() {
  const queryClient = useQueryClient()
  const [requestError, setRequestError] = useState('')
  const query = useQuery({ queryKey: ['admin-reviews'], queryFn: async () => (await api.get<Review[]>('/reviews')).data })
  const mutation = useMutation({
    mutationFn: async (id: number) => api.delete(`/reviews/${id}`),
    onSuccess: () => { setRequestError(''); queryClient.invalidateQueries({ queryKey: ['admin-reviews'] }); queryClient.invalidateQueries({ queryKey: ['public-reviews'] }) },
    onError: (error) => setRequestError(getApiError(error, 'Nem sikerült törölni az értékelést.')),
  })
  return (
    <div className="admin-resource-page">
      <AdminHeading eyebrow="Vendégélmények" title="Értékelések" />
      {requestError && <RequestError error={requestError} clear={() => setRequestError('')} />}
      <div className="admin-panel resource-panel">
        <div className="resource-panel-heading"><div><span className="eyebrow">Visszajelzések</span><h2>Vendégértékelések <span>{query.data?.length ?? ''}</span></h2></div></div>
        {query.isLoading ? <PageLoader label="Értékelések betöltése…" /> : query.error ? <InlineError message={getApiError(query.error, 'Nem sikerült betölteni az értékeléseket.')} /> : query.data?.length ? (
          <div className="admin-review-list">{query.data.map((review) => <article className="admin-review-card" key={review.id}>
            <div className="admin-review-top"><div><span className="review-stars">{'★'.repeat(review.rating)}{'☆'.repeat(5 - review.rating)}</span><strong>{review.guestName}</strong></div><span>{formatDate(review.createdAt)}</span></div>
            <p>{review.comment || 'A vendég szöveges értékelés nélkül adott pontszámot.'}</p>
            <div className="admin-review-bottom"><span>Foglalás #{review.bookingId} · {review.roomNumber}. szoba</span><button type="button" className="icon-action delete-action" aria-label="Értékelés törlése" onClick={() => { if (window.confirm('Biztosan törlöd ezt az értékelést?')) mutation.mutate(review.id) }}><Trash2 size={15} /></button></div>
          </article>)}</div>
        ) : <div className="muted-empty resource-empty">Még nem érkezett vendégértékelés.</div>}
      </div>
    </div>
  )
}

export function AdminUsersPage() {
  const queryClient = useQueryClient()
  const [requestError, setRequestError] = useState('')
  const query = useQuery({ queryKey: ['admin-users'], queryFn: async () => (await api.get<AdminUser[]>('/admin/users')).data })
  const rolesQuery = useQuery({ queryKey: ['admin-roles'], queryFn: async () => (await api.get<string[]>('/admin/users/roles')).data })
  const mutation = useMutation({
    mutationFn: async ({ id, role }: { id: number; role: string }) => api.put(`/admin/users/${id}/role`, { role }),
    onSuccess: () => { setRequestError(''); queryClient.invalidateQueries({ queryKey: ['admin-users'] }) },
    onError: (error) => setRequestError(getApiError(error, 'Nem sikerült módosítani a szerepkört.')),
  })
  return (
    <div className="admin-resource-page">
      <AdminHeading eyebrow="Hozzáférések és jogosultságok" title="Felhasználók" />
      {requestError && <RequestError error={requestError} clear={() => setRequestError('')} />}
      <div className="admin-panel resource-panel">
        <div className="resource-panel-heading"><div><span className="eyebrow">Fiókok és szerepkörök</span><h2>Rendszerfelhasználók <span>{query.data?.length ?? ''}</span></h2></div></div>
        {query.isLoading ? <PageLoader label="Felhasználók betöltése…" /> : query.error ? <InlineError message={getApiError(query.error, 'Nem sikerült betölteni a felhasználókat.')} /> : (
          <div className="table-scroll"><table className="admin-table"><thead><tr><th>E-mail-cím</th><th>Telefonszám</th><th>Vendégkapcsolat</th><th>Szerepkör</th><th>Fiókállapot</th><th></th></tr></thead><tbody>
            {(query.data ?? []).map((user) => {
              const role = user.roles[0] ?? ''
              return <tr key={user.id}>
                <td><span className="table-primary">{user.email}</span><small className="table-secondary">Felhasználó #{user.id}</small></td><td>{user.phoneNumber || '—'}</td><td>{user.guestId ? `Vendég #${user.guestId}` : 'Nincs vendégprofil'}</td>
                <td><span className={`role-pill ${role === 'Admin' ? 'role-admin' : ''}`}>{role}</span></td>
                <td><span className={`active-pill ${user.isLockedOut ? '' : 'active'}`}>{user.isLockedOut ? 'Zárolva' : 'Aktív'}</span></td>
                <td><select className="table-action-select" aria-label={`${user.email} szerepkörének módosítása`} value={role} disabled={mutation.isPending || rolesQuery.isLoading} onChange={(event) => { if (event.target.value && event.target.value !== role) mutation.mutate({ id: user.id, role: event.target.value }) }}>{(rolesQuery.data ?? ['Guest', 'Admin']).map((item) => <option key={item} value={item}>{item}</option>)}</select></td>
              </tr>
            })}
          </tbody></table></div>
        )}
        <p className="admin-data-warning"><CircleAlert size={15} /> A szerepkör módosítása azonnal érvénybe lép a felhasználó következő API-kérésénél.</p>
      </div>
    </div>
  )
}
