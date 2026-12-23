import type {
  IMessageResponse,
  IRegisterUserRequestBody,
  IResetPasswordRequestBody,
  ISignInRequestBody,
  ISignInResponseBody,
} from '../models/Auth'
import { postJson } from './http'


export function RegisterAccount(body: IRegisterUserRequestBody): Promise<ISignInResponseBody> {
  return postJson<ISignInResponseBody, IRegisterUserRequestBody>('/auth/register', body)
}

export function SignIn(body: ISignInRequestBody): Promise<ISignInResponseBody> {
  return postJson<ISignInResponseBody, ISignInRequestBody>('/auth/login', body)
}

/** Emails a reset link. The answer is the same whether or not the account exists. */
export function ForgotPassword(email: string): Promise<IMessageResponse> {
  return postJson<IMessageResponse>('/auth/forgot-password', { email })
}

export function ResetPassword(body: IResetPasswordRequestBody): Promise<IMessageResponse> {
  return postJson<IMessageResponse, IResetPasswordRequestBody>('/auth/reset-password', body)
}

/** Deletes the signed-in account and everything saved with it. */
export function DeleteAccount(password: string): Promise<IMessageResponse> {
  return postJson<IMessageResponse>('/auth/delete-account', { password })
}
