import { lazy, Suspense, useEffect } from 'react'
import { QueryClient, QueryClientProvider } from '@tanstack/react-query'
import { BrowserRouter, Navigate, Outlet, Route, Routes, useLocation } from 'react-router'
import { PageLoader } from './components/Ui'
import { useAuthStore } from './store/authStore'
import PublicLayout from './layouts/PublicLayout'
import AdminLayout from './layouts/AdminLayout'

const HomePage = lazy(() => import('./pages/HomePage'))
const AuthPage = lazy(() => import('./pages/AuthPage'))
const BookingPage = lazy(() => import('./pages/BookingPage'))
const AccountPage = lazy(() => import('./pages/AccountPage'))
const AdminDashboard = lazy(() => import('./pages/admin/AdminDashboard'))
const AdminBookingsPage = lazy(() => import('./pages/admin/AdminManagement').then((module) => ({ default: module.AdminBookingsPage })))
const AdminGuestsPage = lazy(() => import('./pages/admin/AdminManagement').then((module) => ({ default: module.AdminGuestsPage })))
const AdminReviewsPage = lazy(() => import('./pages/admin/AdminManagement').then((module) => ({ default: module.AdminReviewsPage })))
const AdminRoomsPage = lazy(() => import('./pages/admin/AdminManagement').then((module) => ({ default: module.AdminRoomsPage })))
const AdminUsersPage = lazy(() => import('./pages/admin/AdminManagement').then((module) => ({ default: module.AdminUsersPage })))

const queryClient = new QueryClient({
  defaultOptions: {
    queries: { staleTime: 30_000, retry: 1, refetchOnWindowFocus: false },
    mutations: { retry: 0 },
  },
})

function SessionInitializer() {
  const initialize = useAuthStore((state) => state.initialize)
  const clearUser = useAuthStore((state) => state.clearUser)

  useEffect(() => { void initialize() }, [initialize])
  useEffect(() => {
    const expireSession = () => clearUser()
    window.addEventListener('panzio:session-expired', expireSession)
    return () => window.removeEventListener('panzio:session-expired', expireSession)
  }, [clearUser])

  return <Outlet />
}

function GuestRoute() {
  const user = useAuthStore((state) => state.user)
  const initialized = useAuthStore((state) => state.initialized)
  const location = useLocation()
  if (!initialized) return <PageLoader label="Vendégfiók ellenőrzése…" />
  if (!user) return <Navigate to="/belepes" replace state={{ from: `${location.pathname}${location.search}` }} />
  if (user.roles.includes('Admin')) return <Navigate to="/admin" replace />
  return <Outlet />
}

function AdminRoute() {
  const user = useAuthStore((state) => state.user)
  const initialized = useAuthStore((state) => state.initialized)
  const location = useLocation()
  if (!initialized) return <PageLoader label="Adminisztrátori hozzáférés ellenőrzése…" />
  if (!user) return <Navigate to="/belepes" replace state={{ from: `${location.pathname}${location.search}` }} />
  if (!user.roles.includes('Admin')) return <Navigate to="/fiokom" replace />
  return <Outlet />
}

function NotFoundPage() {
  return (
    <section className="not-found-page">
      <span className="eyebrow">Erre még nem vezet ösvény</span>
      <h1>Ez az oldal most pihen.</h1>
      <p>A keresett oldal nem található. Térj vissza a Kisliget főoldalára, és induljunk újra.</p>
      <a href="/" className="button button-green">Vissza a főoldalra <span aria-hidden="true">→</span></a>
    </section>
  )
}

export default function App() {
  return (
    <QueryClientProvider client={queryClient}>
      <BrowserRouter>
        <Suspense fallback={<PageLoader label="Az oldal betöltése…" />}>
          <Routes>
            <Route element={<SessionInitializer />}>
              <Route element={<PublicLayout />}>
                <Route index element={<HomePage />} />
                <Route path="belepes" element={<AuthPage />} />
                <Route element={<GuestRoute />}>
                  <Route path="foglalas" element={<BookingPage />} />
                  <Route path="fiokom" element={<AccountPage />} />
                </Route>
                <Route path="*" element={<NotFoundPage />} />
              </Route>
              <Route element={<AdminRoute />}>
                <Route path="admin" element={<AdminLayout />}>
                  <Route index element={<AdminDashboard />} />
                  <Route path="bookings" element={<AdminBookingsPage />} />
                  <Route path="rooms" element={<AdminRoomsPage />} />
                  <Route path="guests" element={<AdminGuestsPage />} />
                  <Route path="reviews" element={<AdminReviewsPage />} />
                  <Route path="users" element={<AdminUsersPage />} />
                </Route>
              </Route>
              <Route path="*" element={<NotFoundPage />} />
            </Route>
          </Routes>
        </Suspense>
      </BrowserRouter>
    </QueryClientProvider>
  )
}
