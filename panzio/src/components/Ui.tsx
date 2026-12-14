import { CircleAlert, LoaderCircle } from 'lucide-react'
import type { BookingStatus } from '../types'

export function PageLoader({ label = 'Egy pillanat…' }: { label?: string }) {
  return (
    <div className="page-loader" role="status">
      <LoaderCircle className="spin" size={23} />
      <span>{label}</span>
    </div>
  )
}

export function InlineError({ message }: { message: string }) {
  return (
    <div className="inline-error" role="alert">
      <CircleAlert size={18} />
      <span>{message}</span>
    </div>
  )
}

const statusNames: Record<BookingStatus, string> = {
  Pending: 'Függőben',
  Confirmed: 'Visszaigazolva',
  CheckedIn: 'Bejelentkezett',
  CheckedOut: 'Lezárult',
  Cancelled: 'Lemondva',
}

export function StatusPill({ status }: { status: BookingStatus }) {
  return <span className={`status-pill status-${status.toLowerCase()}`}>{statusNames[status]}</span>
}

export function SectionHeading({
  eyebrow,
  title,
  description,
  light = false,
}: {
  eyebrow: string
  title: string
  description?: string
  light?: boolean
}) {
  return (
    <div className={`section-heading ${light ? 'section-heading-light' : ''}`}>
      <span className="eyebrow">{eyebrow}</span>
      <h2>{title}</h2>
      {description && <p>{description}</p>}
    </div>
  )
}
