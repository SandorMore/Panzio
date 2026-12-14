import { useEffect, useState } from 'react'
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowRight, CalendarDays, Check, CircleUserRound, KeyRound, Leaf, LogOut, MessageSquareText, PencilLine, Star } from 'lucide-react'
import { Link, useNavigate } from 'react-router'
import api, { getApiError } from '../lib/api'
import { formatDate, formatPrice } from '../lib/format'
import { InlineError, PageLoader, StatusPill } from '../components/Ui'
import { useAuthStore } from '../store/authStore'
import type { Booking, PagedResult, Review } from '../types'

const profileSchema = z.object({
  name: z.string().trim().min(2, 'A név legalább 2 karakter legyen.').max(100),
  email: z.string().email('Adj meg egy érvényes e-mail-címet.'),
  phoneNumber: z.string().optional(),
})

const passwordSchema = z.object({
  currentPassword: z.string().min(1, 'Add meg a jelenlegi jelszavad.'),
  newPassword: z.string().min(8, 'Az új jelszó legalább 8 karakter legyen.'),
  confirmPassword: z.string().min(1, 'Erősítsd meg az új jelszót.'),
}).refine((value) => value.newPassword === value.confirmPassword, {
  path: ['confirmPassword'],
  message: 'A két új jelszó nem egyezik.',
})

type ProfileValues = z.infer<typeof profileSchema>
type PasswordValues = z.infer<typeof passwordSchema>

export default function AccountPage() {
  const user = useAuthStore((state) => state.user)
  const updateProfile = useAuthStore((state) => state.updateProfile)
  const changePassword = useAuthStore((state) => state.changePassword)
  const signOut = useAuthStore((state) => state.signOut)
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const [activeTab, setActiveTab] = useState<'bookings' | 'profile'>('bookings')
  const [notice, setNotice] = useState('')
  const [error, setError] = useState('')
  const [reviewDrafts, setReviewDrafts] = useState<Record<number, { rating: number; comment: string }>>({})

  const bookingsQuery = useQuery({
    queryKey: ['my-bookings', user?.id],
    queryFn: async () => (await api.get<PagedResult<Booking>>('/bookings/mine', { params: { page: 1, pageSize: 100, sortBy: 'checkInDate', sortDescending: true } })).data,
    enabled: Boolean(user),
  })
  const reviewsQuery = useQuery({
    queryKey: ['public-reviews'],
    queryFn: async () => (await api.get<Review[]>('/reviews')).data,
  })
  const profileForm = useForm<ProfileValues>({
    resolver: zodResolver(profileSchema),
    defaultValues: { name: user?.name ?? '', email: user?.email ?? '', phoneNumber: user?.phoneNumber ?? '' },
  })
  const passwordForm = useForm<PasswordValues>({ resolver: zodResolver(passwordSchema) })

  useEffect(() => {
    if (user) profileForm.reset({ name: user.name, email: user.email, phoneNumber: user.phoneNumber ?? '' })
  }, [user, profileForm])

  const profileMutation = useMutation({
    mutationFn: (values: ProfileValues) => updateProfile(values),
    onSuccess: () => { setNotice('A profiladataidat sikeresen frissítettük.'); setError('') },
    onError: (requestError) => { setError(getApiError(requestError, 'Nem sikerült menteni a profilodat.')); setNotice('') },
  })
  const passwordMutation = useMutation({
    mutationFn: async (values: PasswordValues) => changePassword(values.currentPassword, values.newPassword),
    onSuccess: () => {
      setNotice('A jelszavad megváltozott. A folytatáshoz jelentkezz be újra.')
      setError('')
      setTimeout(() => navigate('/belepes', { replace: true }), 1400)
    },
    onError: (requestError) => { setError(getApiError(requestError, 'Nem sikerült megváltoztatni a jelszavad.')); setNotice('') },
  })
  const cancelMutation = useMutation({
    mutationFn: async (bookingId: number) => api.patch(`/bookings/${bookingId}/status`, { status: 'Cancelled' }),
    onSuccess: () => {
      setNotice('A foglalást lemondtuk.')
      setError('')
      queryClient.invalidateQueries({ queryKey: ['my-bookings'] })
    },
    onError: (requestError) => { setError(getApiError(requestError, 'Ezt a foglalást most nem tudjuk lemondani.')); setNotice('') },
  })
  const reviewMutation = useMutation({
    mutationFn: async ({ bookingId, rating, comment }: { bookingId: number; rating: number; comment: string }) =>
      api.post('/reviews', { bookingId, rating, comment: comment.trim() || null }),
    onSuccess: () => {
      setNotice('Köszönjük, hogy megosztottad az élményed!')
      setError('')
      queryClient.invalidateQueries({ queryKey: ['my-bookings'] })
      queryClient.invalidateQueries({ queryKey: ['public-reviews'] })
    },
    onError: (requestError) => { setError(getApiError(requestError, 'Nem sikerült elküldeni az értékelést.')); setNotice('') },
  })

  const bookings = bookingsQuery.data?.items ?? []
  const reviewedBookingIds = new Set((reviewsQuery.data ?? []).map((review) => review.bookingId))
  const greetingName = user?.name.trim().split(/\s+/)[0] || 'Vendég'

  const onSignOut = async () => {
    try {
      await signOut()
      navigate('/', { replace: true })
    } catch (requestError) {
      setError(getApiError(requestError, 'Nem sikerült kijelentkezni. Ellenőrizd a kapcsolatot, és próbáld újra.'))
      setNotice('')
    }
  }

  return (
    <section className="account-page section-pad">
      <div className="page-container">
        <div className="account-welcome">
          <div className="account-welcome-icon"><Leaf size={19} /></div>
          <div><span className="eyebrow">Vendégfiók</span><h1>Szia, {greetingName}!</h1><p>Jó, hogy itt vagy. Itt találod a pihenéseid részleteit.</p></div>
          <button type="button" className="text-button account-logout" onClick={onSignOut}><LogOut size={15} /> Kilépés</button>
        </div>

        {(notice || error) && <div className={error ? 'form-alert' : 'success-alert'} role={error ? 'alert' : 'status'}>{error || notice}</div>}

        <div className="account-layout">
          <aside className="account-sidebar">
            <div className="account-user-card"><span className="account-avatar">{user?.name.split(' ').map((part) => part[0]).slice(0, 2).join('')}</span><strong>{user?.name}</strong><small>{user?.email}</small></div>
            <nav className="account-menu" aria-label="Fiók menü">
              <button type="button" className={activeTab === 'bookings' ? 'is-active' : ''} onClick={() => setActiveTab('bookings')}><CalendarDays size={17} /> Foglalásaim</button>
              <button type="button" className={activeTab === 'profile' ? 'is-active' : ''} onClick={() => setActiveTab('profile')}><CircleUserRound size={17} /> Adataim</button>
              <Link to="/#foglalas"><PencilLine size={17} /> Új foglalás <ArrowRight size={14} /></Link>
            </nav>
            <div className="account-help"><span>Új pihenést tervezel?</span><Link to="/#foglalas">Szabad szobák megtekintése</Link></div>
          </aside>

          <div className="account-content">
            {activeTab === 'bookings' ? (
              <>
                <div className="account-content-heading"><div><span className="eyebrow">A Kisligetben töltött idő</span><h2>Foglalásaim</h2></div><Link to="/#foglalas" className="button button-green button-small">Új foglalás <ArrowRight size={15} /></Link></div>
                {bookingsQuery.isLoading ? <PageLoader label="Foglalásaid betöltése…" /> : bookingsQuery.error ? <InlineError message={getApiError(bookingsQuery.error, 'Nem sikerült betölteni a foglalásaidat.')} /> : bookings.length ? (
                  <div className="booking-list">
                    {bookings.map((booking) => {
                      const canCancel = ['Pending', 'Confirmed'].includes(booking.status) && booking.checkInDate > new Date().toISOString().slice(0, 10)
                      const canReview = booking.status === 'CheckedOut' && !reviewedBookingIds.has(booking.id)
                      const draft = reviewDrafts[booking.id] ?? { rating: 5, comment: '' }
                      return (
                        <article className="booking-card" key={booking.id}>
                          <div className="booking-card-top"><div className="booking-card-room"><span className="booking-room-icon"><Leaf size={18} /></span><div><span className="booking-ref">FOGLALÁS · #{booking.id}</span><h3>{booking.roomTypeName}</h3></div></div><StatusPill status={booking.status} /></div>
                          <div className="booking-card-details">
                            <span><small>Érkezés</small><strong>{formatDate(booking.checkInDate)}</strong></span>
                            <span><small>Távozás</small><strong>{formatDate(booking.checkOutDate)}</strong></span>
                            <span><small>Vendégek</small><strong>{booking.numberOfGuests} fő</strong></span>
                            <span><small>Végösszeg</small><strong>{formatPrice(booking.totalPrice)}</strong></span>
                          </div>
                          {canCancel && <button type="button" className="cancel-booking" disabled={cancelMutation.isPending} onClick={() => {
                            if (window.confirm('Biztosan le szeretnéd mondani ezt a foglalást?')) cancelMutation.mutate(booking.id)
                          }}>Foglalás lemondása</button>}
                          {booking.status === 'CheckedOut' && reviewedBookingIds.has(booking.id) && <div className="review-already"><Check size={15} /> Köszönjük, hogy értékelted ezt a pihenést.</div>}
                          {canReview && (
                            <div className="review-editor">
                              <div><MessageSquareText size={16} /><strong>Hogy érezted magad nálunk?</strong></div>
                              <div className="rating-picker" role="group" aria-label="Értékelés">
                                {[1, 2, 3, 4, 5].map((rating) => <button type="button" key={rating} aria-label={`${rating} csillag`} onClick={() => setReviewDrafts((drafts) => ({ ...drafts, [booking.id]: { ...draft, rating } }))} className={rating <= draft.rating ? 'selected' : ''}><Star size={18} fill="currentColor" /></button>)}
                              </div>
                              <textarea aria-label="Értékelés szövege" placeholder="Oszd meg velünk és más vendégekkel…" value={draft.comment} maxLength={1000} onChange={(event) => setReviewDrafts((drafts) => ({ ...drafts, [booking.id]: { ...draft, comment: event.target.value } }))} />
                              <button type="button" className="text-link" disabled={reviewMutation.isPending} onClick={() => reviewMutation.mutate({ bookingId: booking.id, ...draft })}>{reviewMutation.isPending ? 'Küldés…' : 'Értékelés elküldése'} <ArrowRight size={15} /></button>
                            </div>
                          )}
                        </article>
                      )
                    })}
                  </div>
                ) : (
                  <div className="account-empty"><span className="empty-icon"><CalendarDays size={22} /></span><h3>Még nincs foglalásod.</h3><p>Az első pihenésed itt kezdődik — válassz egy szabad szobát!</p><Link to="/#foglalas" className="button button-green">Szobát keresek <ArrowRight size={15} /></Link></div>
                )}
              </>
            ) : (
              <>
                <div className="account-content-heading"><div><span className="eyebrow">Mindig naprakészen</span><h2>Személyes adataim</h2></div></div>
                <div className="profile-panel">
                  <div className="profile-panel-heading"><span className="profile-panel-icon"><CircleUserRound size={19} /></span><div><strong>Alapadatok</strong><small>Módosítsd az elérhetőségeidet</small></div></div>
                  <form className="stacked-form" onSubmit={profileForm.handleSubmit((values) => profileMutation.mutate(values))} noValidate>
                    <label className="form-field"><span>Teljes név</span><input autoComplete="name" {...profileForm.register('name')} />{profileForm.formState.errors.name && <small className="field-error">{profileForm.formState.errors.name.message}</small>}</label>
                    <label className="form-field"><span>E-mail-cím</span><input type="email" autoComplete="email" {...profileForm.register('email')} />{profileForm.formState.errors.email && <small className="field-error">{profileForm.formState.errors.email.message}</small>}</label>
                    <label className="form-field"><span>Telefonszám</span><input type="tel" autoComplete="tel" {...profileForm.register('phoneNumber')} /></label>
                    <button type="submit" className="button button-green form-submit" disabled={profileMutation.isPending}>{profileMutation.isPending ? 'Mentés…' : 'Adatok mentése'} <Check size={16} /></button>
                  </form>
                </div>
                <div className="profile-panel password-panel">
                  <div className="profile-panel-heading"><span className="profile-panel-icon"><KeyRound size={18} /></span><div><strong>Jelszó módosítása</strong><small>Válassz egy biztonságos, új jelszót</small></div></div>
                  <form className="stacked-form" onSubmit={passwordForm.handleSubmit((values) => passwordMutation.mutate(values))} noValidate>
                    <label className="form-field"><span>Jelenlegi jelszó</span><input type="password" autoComplete="current-password" {...passwordForm.register('currentPassword')} />{passwordForm.formState.errors.currentPassword && <small className="field-error">{passwordForm.formState.errors.currentPassword.message}</small>}</label>
                    <div className="form-row">
                      <label className="form-field"><span>Új jelszó</span><input type="password" autoComplete="new-password" {...passwordForm.register('newPassword')} />{passwordForm.formState.errors.newPassword && <small className="field-error">{passwordForm.formState.errors.newPassword.message}</small>}</label>
                      <label className="form-field"><span>Újra</span><input type="password" autoComplete="new-password" {...passwordForm.register('confirmPassword')} />{passwordForm.formState.errors.confirmPassword && <small className="field-error">{passwordForm.formState.errors.confirmPassword.message}</small>}</label>
                    </div>
                    <button type="submit" className="button button-dark form-submit" disabled={passwordMutation.isPending}>{passwordMutation.isPending ? 'Módosítás…' : 'Jelszó módosítása'} <KeyRound size={16} /></button>
                  </form>
                </div>
              </>
            )}
          </div>
        </div>
      </div>
    </section>
  )
}
