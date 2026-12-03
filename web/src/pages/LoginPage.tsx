import { zodResolver } from '@hookform/resolvers/zod'
import { useForm } from 'react-hook-form'
import { Navigate } from 'react-router'
import { z } from 'zod'
import { ApiError } from '../api/client'
import { login } from '../auth/authApi'
import { useAuthStore } from '../auth/session'

const schema = z.object({
  email: z.email('Email no válido'),
  password: z.string().min(1, 'La contraseña es obligatoria'),
})

type LoginForm = z.infer<typeof schema>

export function LoginPage() {
  const status = useAuthStore((s) => s.status)
  const {
    register,
    handleSubmit,
    setError,
    formState: { errors, isSubmitting },
  } = useForm<LoginForm>({ resolver: zodResolver(schema) })

  if (status === 'authenticated') return <Navigate to="/" replace />

  const onSubmit = async ({ email, password }: LoginForm) => {
    try {
      await login(email, password)
    } catch (e) {
      const status = e instanceof ApiError ? e.status : 0
      setError('root', {
        message:
          status === 401 ? 'Email o contraseña incorrectos.'
          : status === 429 ? 'Demasiados intentos. Espera un minuto.'
          : 'No se pudo conectar con el servidor.',
      })
    }
  }

  return (
    <form className="card login" onSubmit={handleSubmit(onSubmit)}>
      <h1>OrderFlow</h1>
      <input placeholder="customer@orderflow.dev" autoComplete="username" {...register('email')} />
      <span className="error">{errors.email?.message}</span>
      <input type="password" placeholder="Contraseña" autoComplete="current-password" {...register('password')} />
      <span className="error">{errors.password?.message}</span>
      <button disabled={isSubmitting}>{isSubmitting ? 'Entrando…' : 'Entrar'}</button>
      <span className="error">{errors.root?.message}</span>
    </form>
  )
}