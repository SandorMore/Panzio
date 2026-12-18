import { useEffect, useState } from 'react'
import { Link, Outlet, useLocation, useNavigate } from 'react-router'
import { ArrowUpRight, Menu, Phone, Sparkles, X } from 'lucide-react'
import { useAuthStore } from '../store/authStore'
import { getApiError } from '../lib/api'

const currentYear = new Date().getFullYear()

export default function PublicLayout() {
  const [menuOpen, setMenuOpen] = useState(false)
  const user = useAuthStore((state) => state.user)
  const signOut = useAuthStore((state) => state.signOut)
  const [signOutError, setSignOutError] = useState('')
  const navigate = useNavigate()
  const location = useLocation()

  const closeMenu = () => setMenuOpen(false)

  useEffect(() => {
    if (!location.hash) return

    const frame = window.requestAnimationFrame(() => {
      document.getElementById(location.hash.slice(1))?.scrollIntoView({ block: 'start' })
    })
    return () => window.cancelAnimationFrame(frame)
  }, [location.hash, location.key, location.pathname])

  const handleSignOut = async () => {
    try {
      await signOut()
      closeMenu()
      navigate('/')
    } catch (error) {
      setSignOutError(getApiError(error, 'Nem sikerült kijelentkezni. Ellenőrizd a kapcsolatot, és próbáld újra.'))
    }
  }

  return (
    <div className="public-shell">
      <header className="site-header">
        <div className="announcement">
          <Sparkles size={14} />
          <span>Természetközeli pihenés — tervezd meg a következő kikapcsolódást</span>
          <span className="announcement-divider">·</span>
          <Link to="/#foglalas">Közvetlen foglalás</Link>
        </div>
        <div className="nav-wrap">
          <Link className="brand" to="/#hero" onClick={closeMenu} aria-label="Kisliget Panzió – főoldal">
            <span className="brand-mark">K</span>
            <span className="brand-copy">
              <span>KISLIGET</span>
              <small>P A N Z I Ó</small>
            </span>
          </Link>

          <button
            type="button"
            className="mobile-menu-toggle"
            onClick={() => setMenuOpen((open) => !open)}
            aria-label={menuOpen ? 'Menü bezárása' : 'Menü megnyitása'}
            aria-expanded={menuOpen}
          >
            {menuOpen ? <X size={21} /> : <Menu size={21} />}
          </button>

          <nav className={`main-nav ${menuOpen ? 'is-open' : ''}`} aria-label="Fő navigáció">
            <Link to="/#szobak" className={location.hash === '#szobak' ? 'active' : undefined} onClick={closeMenu}>Szobáink</Link>
            <Link to="/#elmenyek" className={location.hash === '#elmenyek' ? 'active' : undefined} onClick={closeMenu}>Élmények</Link>
            <Link to="/#velemenyek" className={location.hash === '#velemenyek' ? 'active' : undefined} onClick={closeMenu}>Vendégeink mondták</Link>
            <Link to="/#foglalas" className="mobile-contact" onClick={closeMenu}>
              <Phone size={15} /> Foglalási segítség
            </Link>
            {user?.roles.includes('Admin') && (
              <Link to="/admin" className="nav-admin-link" onClick={closeMenu}>Admin</Link>
            )}
            {user ? (
              <div className="nav-account">
                <Link
                  to="/fiokom"
                  className="account-link"
                  onClick={closeMenu}
                  aria-current={location.pathname === '/fiokom' ? 'page' : undefined}
                >
                  {user.name.split(' ')[0]}
                </Link>
                <button type="button" className="text-button" onClick={handleSignOut}>Kilépés</button>
              </div>
            ) : (
              <Link to="/belepes" className="nav-login" onClick={closeMenu}>Belépés</Link>
            )}
            <Link to="/#foglalas" className="button button-dark nav-booking" onClick={closeMenu}>
              Foglalás <ArrowUpRight size={15} />
            </Link>
          </nav>
        </div>
        {signOutError && <div className="nav-signout-error" role="alert">{signOutError}</div>}
      </header>

      <main>
        <Outlet />
      </main>

      <footer className="site-footer">
        <div className="footer-main">
          <div className="footer-brand">
            <Link className="brand brand-light" to="/">
              <span className="brand-mark">K</span>
              <span className="brand-copy"><span>KISLIGET</span><small>P A N Z I Ó</small></span>
            </Link>
            <p>Egy hely, ahol lelassul az idő.<br />Szeretettel várunk egy kis feltöltődésre.</p>
          </div>
          <div className="footer-column">
            <span className="footer-heading">Fedezd fel</span>
            <Link to="/#szobak">Szobáink</Link>
            <Link to="/#elmenyek">Élmények</Link>
            <Link to="/#velemenyek">Vendégvélemények</Link>
          </div>
          <div className="footer-column">
            <span className="footer-heading">Kapcsolat</span>
            <Link to="/#foglalas">Foglalási segítség</Link>
            <Link to="/fiokom">Vendégfiók</Link>
            <Link to="/#szobak">Szobáink</Link>
          </div>
          <div className="footer-note">
            <span className="footer-heading">Egy kis kikapcsolódás?</span>
            <p>Friss levegő, lassú reggelek és egy hely, ahová jó megérkezni.</p>
            <Link to="/#foglalas" className="footer-cta">Megnézem a szabad szobákat <ArrowUpRight size={15} /></Link>
          </div>
        </div>
        <div className="footer-bottom">
          <span>© {currentYear} Kisliget Panzió</span>
          <span>Készült szeretettel, a nyugalom jegyében</span>
          <Link to="/belepes">Munkatársaknak</Link>
        </div>
      </footer>
    </div>
  )
}
