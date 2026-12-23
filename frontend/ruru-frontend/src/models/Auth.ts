export interface IRegisterUserRequestBody {
    firstName :string,
    lastName: string,
    email: string,
    /** ISO date, e.g. 1994-06-15. */
    dateOfBirth: string,
    password: string,
    confirmPassword: string
}

export interface IResetPasswordRequestBody {
    email: string,
    /** From the emailed link. */
    token: string,
    password: string,
    confirmPassword: string
}

export interface IMessageResponse {
    message: string
}

export interface ISignInRequestBody {
    email: string,
    password: string
}

export interface ISignInResponseBody {
    message: string,
    token?: string
}


