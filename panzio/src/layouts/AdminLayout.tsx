import { useState } from 'react'
import { Link, NavLink, Outlet, useNavigate } from 'react-router'
import { BarChart3, BedDouble, CalendarCheck, ChevronLeft, ChevronRight, DoorOpen, House, Menu, MessageSquareQuote, Users, X } from 'lucide-react'
import { useAuthStore } from '../store/authStore'
import { getApiError } from '../lib/api'

const navigation = [
  { to: '/admin', label: 'Áttekintés', icon: House, end: true },
  { to: '/admin/bookings', label: 'Foglalások', icon: CalendarCheck },
  { to: '/admin/rooms', label: 'Szobák', icon: BedDouble },
  { to: '/admin/guests', label: 'Vendégek', icon: Users },
  { to: '/admin/reviews', label: 'Értékelések', icon: MessageSquareQuote },
  { to: '/admin/users', label: 'Felhasználók', icon: BarChart3 },
]

export default function AdminLayout() {
  const [sidebarOpen, setSidebarOpen] = useState(false)
  const [collapsed, setCollapsed] = useState(false)
  const [signOutError, setSignOutError] = useState('')
  const user = useAuthStore((state) => state.user)
  const signOut = useAuthStore((state) => state.signOut)
  const navigate = useNavigate()

  const leaveAdmin = async () => {
    try {
      await signOut()
      navigate('/')
    } catch (error) {
      setSignOutError(getApiError(error, 'Nem sikerült kijelentkezni. Ellenőrizd a kapcsolatot, és próbáld újra.'))
    }
  }

  return (
    <div className={`admin-shell ${collapsed ? 'sidebar-collapsed' : ''}`}>
      {sidebarOpen && <button className="sidebar-backdrop" aria-label="Menü bezárása" onClick={() => setSidebarOpen(false)} />}
      <aside className={`admin-sidebar ${sidebarOpen ? 'mobile-open' : ''}`}>
        <Link to="/admin" className="admin-brand" onClick={() => setSidebarOpen(false)}>
          <span className="brand-mark">K</span>
          <span><strong>KISLIGET</strong><small>ADMIN FELÜLET</small></span>
        </Link>
        <div className="admin-nav-caption">MUNKATERÜLET</div>
        <nav className="admin-navigation" aria-label="Adminisztráció">
          {navigation.map(({ to, label, icon: Icon, end }) => (
            <NavLink key={to} to={to} end={end} onClick={() => setSidebarOpen(false)}>
              <Icon size={18} /><span>{label}</span>
            </NavLink>
          ))}
        </nav>
        <div className="sidebar-bottom">
          <div className="admin-account-badge"><span>{user?.name.split(' ').map((part) => part[0]).slice(0, 2).join('')}</span><div><strong>{user?.name}</strong><small>Rendszergazda</small></div></div>
          <button type="button" className="admin-logout" onClick={leaveAdmin}><DoorOpen size={17} /><span>Kijelentkezés</span></button>
        </div>
        <button type="button" className="sidebar-collapse" onClick={() => setCollapsed((value) => !value)} aria-label={collapsed ? 'Menü kibontása' : 'Menü összecsukása'}>
          {collapsed ? <ChevronRight size={17} /> : <ChevronLeft size={17} />}
        </button>
      </aside>
      <div className="admin-main">
        <header className="admin-topbar">
          <button type="button" className="admin-mobile-toggle" aria-label="Menü megnyitása" onClick={() => setSidebarOpen((open) => !open)}>
            {sidebarOpen ? <X size={20} /> : <Menu size={20} />}
          </button>
          <div className="admin-breadcrumb"><span>Vezérlőpult</span><ChevronRight size={14} /><strong>Kisliget Panzió</strong></div>
          <div className="admin-topbar-right"><span className="admin-live"><i /> Rendszer aktív</span><Link to="/" target="_blank" rel="noreferrer">Vendégoldal <ChevronRight size={14} /></Link></div>
        </header>
        {signOutError && <div className="admin-signout-error" role="alert">{signOutError}</div>}
        <main className="admin-content"><Outlet /></main>
      </div>
    </div>
  )
}
