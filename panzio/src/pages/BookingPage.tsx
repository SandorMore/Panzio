import { useState } from 'react'
import { useMutation, useQuery } from '@tanstack/react-query'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, ArrowRight, CheckCircle2, Leaf, LockKeyhole } from 'lucide-react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router'
import api, { getApiError } from '../lib/api'
import { formatPrice } from '../lib/format'
import { InlineError, PageLoader } from '../components/Ui'
import type { Booking, Room } from '../types'
import { useAuthStore } from '../store/authStore'

const bookingSchema = z.object({
  checkInDate: z.string().min(1, 'Válassz érkezési dátumot.'),
  checkOutDate: z.string().min(1, 'Válassz távozási dátumot.'),
  numberOfGuests: z.coerce.number().min(1, 'Legalább 1 vendég szükséges.').max(10),
}).refine((value) => value.checkOutDate > value.checkInDate, {
  path: ['checkOutDate'],
  message: 'A távozás napja legyen az érkezés után.',
})

type BookingValues = z.output<typeof bookingSchema>

function nightsBetween(from: string, to: string) {
  return Math.max(0, Math.round((new Date(`${to}T00:00:00`).getTime() - new Date(`${from}T00:00:00`).getTime()) / 86400000))
}

export default function BookingPage() {
  const [params] = useSearchParams()
  const location = useLocation()
  const navigate = useNavigate()
  const user = useAuthStore((state) => state.user)
  const [booking, setBooking] = useState<Booking | null>(null)
  const [requestError, setRequestError] = useState('')
  const roomId = Number(params.get('roomId'))
  const checkInDate = params.get('checkInDate') || ''
  const checkOutDate = params.get('checkOutDate') || ''
  const numberOfGuests = Number(params.get('numberOfGuests')) || 2
  const { data: room, isLoading, error: roomError } = useQuery({
    queryKey: ['room', roomId],
    queryFn: async () => (await api.get<Room>(`/rooms/${roomId}`)).data,
    enabled: Number.isInteger(roomId) && roomId > 0,
  })

  const { register, handleSubmit, watch, formState: { errors } } = useForm<z.input<typeof bookingSchema>, unknown, BookingValues>({
    resolver: zodResolver(bookingSchema),
    defaultValues: { checkInDate, checkOutDate, numberOfGuests },
  })
  const currentCheckIn = watch('checkInDate')
  const currentCheckOut = watch('checkOutDate')
  const currentGuests = watch('numberOfGuests')
  const nights = nightsBetween(currentCheckIn, currentCheckOut)
  const total = room ? room.pricePerNight * nights : 0

  const mutation = useMutation({
    mutationFn: async (values: BookingValues) => {
      const response = await api.post<Booking>('/bookings', {
        roomId,
        numberOfGuests: values.numberOfGuests,
        checkInDate: values.checkInDate,
        checkOutDate: values.checkOutDate,
      })
      return response.data
    },
    onSuccess: (createdBooking) => {
      setBooking(createdBooking)
      setRequestError('')
    },
    onError: (error) => setRequestError(getApiError(error, 'A foglalás most nem sikerült. Kérjük, próbáld újra.')),
  })

  const submit = (values: BookingValues) => {
    if (!user) {
      navigate('/belepes', { state: { from: `${location.pathname}${location.search}` } })
      return
    }
    if (user.roles.includes('Admin')) {
      setRequestError('Foglalás leadásához vendégfiókkal jelentkezz be.')
      return
    }
    setRequestError('')
    mutation.mutate(values)
  }

  if (!Number.isInteger(roomId) || roomId < 1) {
    return (
      <section className="booking-page">
        <div className="booking-not-found page-container">
          <span className="eyebrow">Foglalás</span><h1>Válassz egy szobát a pihenéshez.</h1>
          <p>Ehhez a foglaláshoz nem találtunk szobát. Nézd meg szabad szobáinkat, és indulhat a tervezés.</p>
          <Link to="/#szobak" className="button button-green">Szobáink megtekintése <ArrowRight size={16} /></Link>
        </div>
      </section>
    )
  }

  return (
    <section className="booking-page section-pad">
      <div className="page-container">
        <Link to="/#szobak" className="back-link"><ArrowLeft size={15} /> Vissza a szobákhoz</Link>
        {booking ? (
          <div className="booking-success">
            <span className="success-icon"><CheckCircle2 size={31} /></span>
            <span className="eyebrow">Már alig várjuk, hogy megérkezz</span>
            <h1>Megkaptuk a foglalásod.</h1>
            <p>A foglalási kérelmed rögzítettük. A visszaigazolás állapotát a fiókodban követheted.</p>
            <div className="success-summary">
              <span>Foglalási azonosító <strong>#{booking.id}</strong></span>
              <span>Szoba <strong>{booking.roomTypeName} · {booking.roomNumber}</strong></span>
              <span>Időszak <strong>{booking.checkInDate} – {booking.checkOutDate}</strong></span>
              <span>Végösszeg <strong>{formatPrice(booking.totalPrice)}</strong></span>
            </div>
            <Link to="/fiokom" className="button button-green">Foglalásaim megtekintése <ArrowRight size={16} /></Link>
          </div>
        ) : (
          <>
            <div className="booking-page-heading">
              <span className="eyebrow">Következő lépés a kikapcsolódáshoz</span>
              <h1>Foglalj egy kis nyugalmat.</h1>
              <p>Nézd át az adatokat, válaszd ki a dátumokat, a többit intézzük mi.</p>
            </div>
            {isLoading ? <PageLoader label="A szoba adatainak betöltése…" /> : roomError || !room ? (
              <InlineError message="Ez a szoba most nem érhető el. Kérjük, válassz másikat." />
            ) : (
              <div className="booking-layout">
                <div className="booking-form-panel">
                  <div className="booking-step"><span>01</span><div><strong>Foglalási adatok</strong><small>Válaszd ki, mikor érkezel</small></div></div>
                  {requestError && <InlineError message={requestError} />}
                  <form className="stacked-form booking-form" onSubmit={handleSubmit(submit)} noValidate>
                    <div className="form-row">
                      <label className="form-field"><span>Érkezés</span><input type="date" min={new Date().toISOString().slice(0, 10)} {...register('checkInDate')} />{errors.checkInDate && <small className="field-error">{errors.checkInDate.message}</small>}</label>
                      <label className="form-field"><span>Távozás</span><input type="date" min={currentCheckIn || undefined} {...register('checkOutDate')} />{errors.checkOutDate && <small className="field-error">{errors.checkOutDate.message}</small>}</label>
                    </div>
                    <label className="form-field form-guests"><span>Vendégek száma</span><select {...register('numberOfGuests')}>{Array.from({ length: Math.min(room.capacity, 6) }, (_, index) => index + 1).map((count) => <option value={count} key={count}>{count} {count === 1 ? 'vendég' : 'vendég'}</option>)}</select>{errors.numberOfGuests && <small className="field-error">{errors.numberOfGuests.message}</small>}</label>
                    <div className="booking-notice"><LockKeyhole size={15} /><span>Biztonságos foglalás — fizetés a helyszínen, a panzióban.</span></div>
                    {!user && <div className="booking-login-note">A foglalás elküldéséhez előbb be kell jelentkezned. <Link to="/belepes" state={{ from: `${location.pathname}${location.search}` }}>Belépés</Link></div>}
                    <button className="button button-green form-submit" type="submit" disabled={mutation.isPending || nights < 1 || Number(currentGuests) > room.capacity}>
                      {mutation.isPending ? 'Foglalás küldése…' : user ? 'Foglalás elküldése' : 'Belépés és folytatás'} <ArrowRight size={17} />
                    </button>
                  </form>
                </div>
                <aside className="booking-summary">
                  <div className="summary-photo"><img src="https://images.unsplash.com/photo-1611892440504-42a792e24d32?auto=format&fit=crop&w=950&q=85" alt={`${room.roomTypeName} szoba`} /><span><Leaf size={13} /> Kisliget szobái</span></div>
                  <div className="summary-content">
                    <span className="eyebrow">A te kuckód</span>
                    <h2>{room.roomTypeName}</h2>
                    <p>{room.capacity} főig · {room.floor}. emelet · {room.number}. szoba</p>
                    <div className="summary-divider" />
                    <div className="summary-price-row"><span>{formatPrice(room.pricePerNight)} × {nights} {nights === 1 ? 'éj' : 'éj'}</span><strong>{formatPrice(total)}</strong></div>
                    <div className="summary-price-row summary-total"><span>Összesen</span><strong>{formatPrice(total)}</strong></div>
                    <small className="summary-footnote">Az ár tartalmazza az ÁFA-t. A pontos összeg a panzió visszaigazolásakor érvényes.</small>
                  </div>
                </aside>
              </div>
            )}
          </>
        )}
      </div>
    </section>
  )
}
