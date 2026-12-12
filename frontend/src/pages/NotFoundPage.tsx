
import { Link } from 'react-router-dom'

export default function NotFoundPage() {
  return (
    <section style={{ padding: '4rem 2rem', textAlign: 'center' }}>
      <h1>404 - Page Not Found</h1>

      <p style={{ margin: '1rem 0', color: '#64748b' }}>
        The page you're looking for doesn't exist.
      </p>

      <Link to="/">Return Home</Link>
    </section>
  )
}
