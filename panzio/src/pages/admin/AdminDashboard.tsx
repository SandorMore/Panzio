import { useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Activity, ArrowDownRight, ArrowRight, ArrowUpRight, BedDouble, CalendarCheck, CircleDollarSign, Clock3, Users } from 'lucide-react'
import { Link } from 'react-router'
import { Bar, BarChart, CartesianGrid, Cell, ResponsiveContainer, Tooltip, XAxis, YAxis } from 'recharts'
import api, { getApiError } from '../../lib/api'
import { formatPrice } from '../../lib/format'
import { InlineError, PageLoader, StatusPill } from '../../components/Ui'
import type { Booking, Occupancy, PagedResult, RevenuePeriod } from '../../types'

const monthLabels = ['jan.', 'febr.', 'márc.', 'ápr.', 'máj.', 'jún.', 'júl.', 'aug.', 'szept.', 'okt.', 'nov.', 'dec.']

function currentDate() {
  const date = new Date()
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`
}

export default function AdminDashboard() {
  const [now] = useState(() => new Date())
  const year = now.getFullYear()
  const yearStart = `${year}-01-01`
  const { data: bookingsData, isLoading: bookingsLoading, error: bookingsError } = useQuery({
    queryKey: ['admin-dashboard-bookings'],
    queryFn: async () => (await api.get<PagedResult<Booking>>('/bookings', { params: { page: 1, pageSize: 100, sortBy: 'createdAt', sortDescending: true } })).data,
  })
  const { data: occupancy, isLoading: occupancyLoading, error: occupancyError } = useQuery({
    queryKey: ['admin-dashboard-occupancy', year],
    queryFn: async () => (await api.get<Occupancy[]>('/reports/occupancy', { params: { from: yearStart, to: currentDate() } })).data,
  })
  const { data: revenue } = useQuery({
    queryKey: ['admin-dashboard-revenue', year],
    queryFn: async () => (await api.get<RevenuePeriod[]>('/reports/revenue', { params: { from: yearStart, to: currentDate() } })).data,
  })
  const { data: guestsData } = useQuery({
    queryKey: ['admin-dashboard-guests'],
    queryFn: async () => (await api.get<PagedResult<{ id: number }>>('/guests', { params: { page: 1, pageSize: 1 } })).data,
  })

  const bookings = bookingsData?.items ?? []
  const pendingCount = bookings.filter((booking) => booking.status === 'Pending').length
  const activeCount = bookings.filter((booking) => ['Confirmed', 'CheckedIn'].includes(booking.status)).length
  const revenueTotal = (revenue ?? []).reduce((sum, item) => sum + item.totalRevenue, 0)
  const occupancyRate = occupancy?.length
    ? occupancy.reduce((sum, item) => sum + item.occupancyRate, 0) / occupancy.length
    : 0
  const chartData = Array.from({ length: 12 }, (_, index) => {
    const month = index + 1
    const item = revenue?.find((period) => period.month === month && period.year === year)
    return { month: monthLabels[index], revenue: item?.totalRevenue ?? 0 }
  })
  const statusData = [
    { name: 'Függőben', value: bookings.filter((item) => item.status === 'Pending').length, color: '#c28e49' },
    { name: 'Visszaigazolva', value: bookings.filter((item) => item.status === 'Confirmed').length, color: '#718c69' },
    { name: 'Bejelentkezett', value: bookings.filter((item) => item.status === 'CheckedIn').length, color: '#55708a' },
    { name: 'Lezárult', value: bookings.filter((item) => item.status === 'CheckedOut').length, color: '#a5b79e' },
  ]

  return (
    <div className="admin-dashboard">
      <div className="admin-page-heading">
        <div><span className="eyebrow">Jó napot, admin</span><h1>Vezérlőpult</h1><p>Íme a panzió aktuális áttekintése.</p></div>
        <span className="admin-date"><Activity size={15} /> {now.toLocaleDateString('hu-HU', { year: 'numeric', month: 'long', day: 'numeric' })}</span>
      </div>
      {(bookingsError || occupancyError) && <InlineError message={getApiError(bookingsError || occupancyError, 'Nem sikerült betölteni az összes statisztikát.')} />}
      {(bookingsLoading || occupancyLoading) ? <PageLoader label="Statisztikák betöltése…" /> : (
        <>
          <div className="stats-grid">
            <article className="stat-card"><span className="stat-icon stat-olive"><CalendarCheck size={19} /></span><span className="stat-label">Összes foglalás</span><strong>{bookingsData?.totalCount ?? 0}</strong><small>minden időszakban</small><span className="stat-mark"><ArrowUpRight size={17} /></span></article>
            <article className="stat-card"><span className="stat-icon stat-amber"><Clock3 size={19} /></span><span className="stat-label">Visszaigazolásra vár</span><strong>{pendingCount}</strong><small>{pendingCount ? 'figyelmet igényel' : 'minden foglalás naprakész'}</small><span className="stat-mark"><ArrowDownRight size={17} /></span></article>
            <article className="stat-card"><span className="stat-icon stat-blue"><BedDouble size={19} /></span><span className="stat-label">Aktív vendégéjszakák</span><strong>{activeCount}</strong><small>visszaigazolt és folyamatban</small><span className="stat-mark"><ArrowUpRight size={17} /></span></article>
            <article className="stat-card"><span className="stat-icon stat-green"><CircleDollarSign size={19} /></span><span className="stat-label">Idei árbevétel</span><strong className="stat-money">{formatPrice(revenueTotal)}</strong><small>{year} · lezárt foglalások</small><span className="stat-mark"><ArrowUpRight size={17} /></span></article>
          </div>
          <div className="dashboard-grid">
            <section className="admin-panel revenue-panel">
              <div className="panel-heading"><div><span className="eyebrow">Pénzügyi áttekintés</span><h2>Árbevétel alakulása</h2></div><span className="panel-period">{year}</span></div>
              <div className="chart-area">
                <ResponsiveContainer width="100%" height="100%">
                  <BarChart data={chartData} margin={{ top: 8, right: 12, left: 0, bottom: 0 }}>
                    <CartesianGrid stroke="#e9e9e2" vertical={false} />
                    <XAxis dataKey="month" axisLine={false} tickLine={false} tick={{ fill: '#8a8b80', fontSize: 11 }} dy={8} />
                    <YAxis axisLine={false} tickLine={false} tick={{ fill: '#8a8b80', fontSize: 10 }} tickFormatter={(value: number) => value > 999999 ? `${(value / 1000000).toFixed(0)}M` : `${Math.round(value / 1000)}k`} width={42} />
                    <Tooltip formatter={(value) => [formatPrice(Number(value)), 'Árbevétel']} cursor={{ fill: '#f0f1eb' }} />
                    <Bar dataKey="revenue" radius={[4, 4, 0, 0]} maxBarSize={28}>
                      {chartData.map((item, index) => <Cell key={item.month} fill={index === now.getMonth() ? '#536b4c' : '#9aab8f'} />)}
                    </Bar>
                  </BarChart>
                </ResponsiveContainer>
              </div>
              <div className="panel-footnote"><span><i className="chart-legend-dot" /> Lezárt foglalások bevétele</span><strong>{formatPrice(revenueTotal)}</strong></div>
            </section>
            <section className="admin-panel occupancy-panel">
              <div className="panel-heading"><div><span className="eyebrow">Kihasználtság</span><h2>Szobatípusok</h2></div><span className="occupancy-overall">{Math.round(occupancyRate * 100)}%</span></div>
              <div className="occupancy-list">
                {(occupancy ?? []).map((item) => (
                  <div className="occupancy-item" key={item.roomTypeId}>
                    <div className="occupancy-label"><strong>{item.roomTypeName}</strong><span>{Math.round(item.occupancyRate * 100)}%</span></div>
                    <div className="progress-track"><span style={{ width: `${Math.min(100, item.occupancyRate * 100)}%` }} /></div>
                    <small>{item.roomCount} szoba · {item.bookedNights} lefoglalt éjszaka</small>
                  </div>
                ))}
                {!occupancy?.length && <span className="muted-empty">Nincs megjeleníthető adat erre az időszakra.</span>}
              </div>
              <div className="panel-footnote"><span><BedDouble size={14} /> Átlagos éves kihasználtság</span><strong>{Math.round(occupancyRate * 100)}%</strong></div>
            </section>
          </div>
          <div className="dashboard-grid dashboard-lower">
            <section className="admin-panel status-panel">
              <div className="panel-heading"><div><span className="eyebrow">Foglalási státuszok</span><h2>Állapotok</h2></div><Link to="/admin/bookings">Összes <ArrowRight size={14} /></Link></div>
              <div className="status-breakdown">{statusData.map((item) => <div key={item.name} className="status-breakdown-row"><i style={{ backgroundColor: item.color }} /><span>{item.name}</span><strong>{item.value}</strong></div>)}</div>
              <div className="status-total"><span>Összesen az aktuális listában</span><strong>{bookings.length}</strong></div>
            </section>
            <section className="admin-panel recent-panel">
              <div className="panel-heading"><div><span className="eyebrow">Legutóbbi aktivitás</span><h2>Friss foglalások</h2></div><Link to="/admin/bookings">Mindet megnézem <ArrowRight size={14} /></Link></div>
              {bookings.slice(0, 5).map((booking) => (
                <div className="recent-booking" key={booking.id}>
                  <span className="recent-avatar">{booking.guestName.split(' ').map((part) => part[0]).slice(0, 2).join('')}</span>
                  <span className="recent-info"><strong>{booking.guestName}</strong><small>{booking.roomTypeName} · {booking.checkInDate}</small></span>
                  <StatusPill status={booking.status} />
                </div>
              ))}
              {!bookings.length && <span className="muted-empty">Még nincsenek foglalások.</span>}
            </section>
          </div>
          <div className="dashboard-bottom-note"><Users size={15} /><span><strong>{guestsData?.totalCount ?? '—'}</strong> regisztrált vendég a Kisliget közösségében.</span><Link to="/admin/guests">Vendégek megtekintése <ArrowRight size={14} /></Link></div>
        </>
      )}
    </div>
  )
}
