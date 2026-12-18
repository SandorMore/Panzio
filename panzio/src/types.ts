export type BookingStatus =
  | 'Pending'
  | 'Confirmed'
  | 'CheckedIn'
  | 'CheckedOut'
  | 'Cancelled'

export interface RoomType {
  id: number
  name: string
  capacity: number
  pricePerNight: number
  description: string | null
}

export interface Room {
  id: number
  number: number
  floor: number
  isActive: boolean
  roomTypeId: number
  roomTypeName: string
  capacity: number
  pricePerNight: number
}

export interface Guest {
  id: number
  name: string
  email: string
  phoneNumber: string | null
  registeredAt: string
}

export interface Booking {
  id: number
  guestId: number
  guestName: string
  roomId: number
  roomNumber: number
  roomTypeName: string
  numberOfGuests: number
  checkInDate: string
  checkOutDate: string
  status: BookingStatus
  totalPrice: number
  createdAt: string
}

export interface Review {
  id: number
  bookingId: number
  guestName: string
  roomNumber: number
  rating: number
  comment: string | null
  createdAt: string
}

export interface PagedResult<T> {
  items: T[]
  totalCount: number
  page: number
  pageSize: number
  totalPages: number
}

export interface User {
  id: number
  email: string
  name: string
  phoneNumber: string | null
  guestId: number | null
  roles: string[]
}

export interface RevenuePeriod {
  year: number
  month: number
  bookingCount: number
  totalRevenue: number
}

export interface Occupancy {
  roomTypeId: number
  roomTypeName: string
  roomCount: number
  bookedNights: number
  availableNights: number
  occupancyRate: number
}
