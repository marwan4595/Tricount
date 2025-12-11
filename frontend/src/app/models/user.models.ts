export interface UserDto {
    id: number,
    email: string,
    full_name: string,
    iban?: string,
    role: string
}