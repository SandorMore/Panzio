import { useState } from 'react'
import { useForm } from 'react-hook-form'
import { z } from 'zod'
import { zodResolver } from '@hookform/resolvers/zod'
import { ArrowLeft, ArrowRight, Eye, EyeOff, Leaf } from 'lucide-react'
import { Link, useLocation, useNavigate } from 'react-router'
import { useAuthStore } from '../store/authStore'
import { getApiError } from '../lib/api'

const signInSchema = z.object({
  email: z.string().email('Adj meg egy érvényes e-mail-címet.'),
  password: z.string().min(1, 'Add meg a jelszavad.'),
})

const registerSchema = z.object({
  name: z.string().trim().min(2, 'A név legalább 2 karakter legyen.').max(100),
  email: z.string().email('Adj meg egy érvényes e-mail-címet.'),
  phoneNumber: z.string().optional(),
  password: z.string().min(8, 'A jelszó legalább 8 karakter legyen.'),
})

type SignInValues = z.infer<typeof signInSchema>
type RegisterValues = z.infer<typeof registerSchema>
const currentYear = new Date().getFullYear()

export default function AuthPage() {
  const [registerMode, setRegisterMode] = useState(false)
  const [passwordVisible, setPasswordVisible] = useState(false)
  const [error, setError] = useState('')
  const [pending, setPending] = useState(false)
  const signIn = useAuthStore((state) => state.signIn)
  const registerGuest = useAuthStore((state) => state.register)
  const location = useLocation()
  const navigate = useNavigate()
  const returnTo = (location.state as { from?: string } | null)?.from

  const signInForm = useForm<SignInValues>({ resolver: zodResolver(signInSchema) })
  const registerForm = useForm<RegisterValues>({ resolver: zodResolver(registerSchema) })

  const finishAuth = (isAdmin: boolean) => {
    navigate(returnTo || (isAdmin ? '/admin' : '/fiokom'), { replace: true })
  }

  const submitSignIn = async (values: SignInValues) => {
    setPending(true)
    setError('')
    try {
      const user = await signIn(values.email, values.password)
      finishAuth(user.roles.includes('Admin'))
    } catch (requestError) {
      setError(getApiError(requestError, 'Nem sikerült bejelentkezni. Ellenőrizd az adataidat, és próbáld újra.'))
    } finally {
      setPending(false)
    }
  }

  const submitRegistration = async (values: RegisterValues) => {
    setPending(true)
    setError('')
    try {
      const user = await registerGuest(values)
      finishAuth(user.roles.includes('Admin'))
    } catch (requestError) {
      setError(getApiError(requestError, 'Most nem sikerült létrehozni a fiókot. Próbáld újra.'))
    } finally {
      setPending(false)
    }
  }

  const toggleMode = () => {
    setRegisterMode((current) => !current)
    setError('')
  }

  return (
    <div className="auth-page">
      <div className="auth-photo">
        <div className="auth-photo-overlay" />
        <Link to="/" className="auth-back"><ArrowLeft size={16} /> Vissza a Kisligetbe</Link>
        <div className="auth-photo-copy">
          <Leaf size={24} />
          <p>„Néha a legjobb terv,<br />ha hagyod, hogy lelassuljon<br />körülötted a világ.”</p>
          <span>Kisliget · lelassulás</span>
        </div>
      </div>
      <div className="auth-form-side">
        <Link to="/" className="brand auth-brand">
          <span className="brand-mark">K</span>
          <span className="brand-copy"><span>KISLIGET</span><small>P A N Z I Ó</small></span>
        </Link>
        <div className="auth-form-wrap">
          <span className="eyebrow">{registerMode ? 'Örülünk, hogy csatlakozol' : 'Jó újra látni'}</span>
          <h1>{registerMode ? 'Legyen saját fiókod.' : 'Érkezz meg hozzánk.'}</h1>
          <p className="auth-intro">{registerMode ? 'Hozd létre fiókodat, hogy könnyedén intézhesd a foglalásaidat.' : 'Lépj be, és nézd meg a foglalásaidat vagy tervezz egy új pihenést.'}</p>

          {error && <div className="form-alert" role="alert">{error}</div>}

          {registerMode ? (
            <form className="stacked-form" onSubmit={registerForm.handleSubmit(submitRegistration)} noValidate>
              <label className="form-field">
                <span>Teljes neved</span>
                <input autoComplete="name" placeholder="pl. Kiss Anna" {...registerForm.register('name')} />
                {registerForm.formState.errors.name && <small className="field-error">{registerForm.formState.errors.name.message}</small>}
              </label>
              <label className="form-field">
                <span>E-mail-cím</span>
                <input autoComplete="email" type="email" placeholder="anna@email.hu" {...registerForm.register('email')} />
                {registerForm.formState.errors.email && <small className="field-error">{registerForm.formState.errors.email.message}</small>}
              </label>
              <label className="form-field">
                <span>Telefonszám <small>(nem kötelező)</small></span>
                <input autoComplete="tel" type="tel" placeholder="+36" {...registerForm.register('phoneNumber')} />
              </label>
              <label className="form-field">
                <span>Jelszó</span>
                <span className="password-input">
                  <input autoComplete="new-password" type={passwordVisible ? 'text' : 'password'} placeholder="Legalább 8 karakter" {...registerForm.register('password')} />
                  <button type="button" className="password-toggle" onClick={() => setPasswordVisible((visible) => !visible)} aria-label={passwordVisible ? 'Jelszó elrejtése' : 'Jelszó megjelenítése'}>
                    {passwordVisible ? <EyeOff size={17} /> : <Eye size={17} />}
                  </button>
                </span>
                {registerForm.formState.errors.password && <small className="field-error">{registerForm.formState.errors.password.message}</small>}
              </label>
              <button type="submit" className="button button-green form-submit" disabled={pending}>
                {pending ? 'Fiók létrehozása…' : 'Fiók létrehozása'} <ArrowRight size={17} />
              </button>
            </form>
          ) : (
            <form className="stacked-form" onSubmit={signInForm.handleSubmit(submitSignIn)} noValidate>
              <label className="form-field">
                <span>E-mail-cím</span>
                <input autoComplete="email" type="email" placeholder="anna@email.hu" {...signInForm.register('email')} />
                {signInForm.formState.errors.email && <small className="field-error">{signInForm.formState.errors.email.message}</small>}
              </label>
              <label className="form-field">
                <span>Jelszó</span>
                <span className="password-input">
                  <input autoComplete="current-password" type={passwordVisible ? 'text' : 'password'} placeholder="Add meg a jelszavad" {...signInForm.register('password')} />
                  <button type="button" className="password-toggle" onClick={() => setPasswordVisible((visible) => !visible)} aria-label={passwordVisible ? 'Jelszó elrejtése' : 'Jelszó megjelenítése'}>
                    {passwordVisible ? <EyeOff size={17} /> : <Eye size={17} />}
                  </button>
                </span>
                {signInForm.formState.errors.password && <small className="field-error">{signInForm.formState.errors.password.message}</small>}
              </label>
              <button type="submit" className="button button-green form-submit" disabled={pending}>
                {pending ? 'Bejelentkezés…' : 'Bejelentkezem'} <ArrowRight size={17} />
              </button>
            </form>
          )}

          <div className="auth-switch">
            <span>{registerMode ? 'Már van fiókod?' : 'Még nem jártál nálunk?'}</span>
            <button type="button" onClick={toggleMode}>{registerMode ? 'Belépés' : 'Fiók létrehozása'}</button>
          </div>
          <p className="auth-privacy">Adataidat bizalmasan kezeljük. A jelszavadat biztonságosan tároljuk.</p>
        </div>
        <div className="auth-bottom"><span>© {currentYear} Kisliget Panzió</span><span>Vendégeink kényelméért</span></div>
      </div>
    </div>
  )
}
