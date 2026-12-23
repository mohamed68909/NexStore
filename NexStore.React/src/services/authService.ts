import api from './api'
import type { OtpChallengeDto, UserDto, UserProfile, RegisterDto, LoginDto } from '../types'

// Extend types locally for this service
interface UpdateProfileDto {
  name: string
  address: string
  city: string
  phoneNumber?: string
}

interface ChangePasswordDto {
  currentPassword: string
  newPassword: string
}

export const authService = {
  register: (dto: RegisterDto) =>
    api.post<OtpChallengeDto>('/auth/register', dto).then((r) => r.data),

  login: (dto: LoginDto) =>
    api.post<OtpChallengeDto>('/auth/login', dto).then((r) => r.data),

  verifyOtp: (email: string, otp: string) =>
    api.post('/auth/verify-otp', { email, otp }),

  verifyLoginOtp: (email: string, otp: string) =>
    api.post<UserDto>('/auth/verify-login-otp', { email, otp }).then((r) => r.data),

  resendVerification: (email: string) =>
    api.post('/auth/resend-verification', { email }),

  me: () =>
    api.get<UserDto>('/auth/me').then((r) => r.data),

  getProfile: () =>
    api.get<UserProfile>('/account/me').then((r) => r.data),

  updateProfile: (dto: UpdateProfileDto) =>
    api.put<UserProfile>('/account/profile', dto).then((r) => r.data),

  changePassword: (dto: ChangePasswordDto) =>
    api.post('/account/change-password', dto),
}
