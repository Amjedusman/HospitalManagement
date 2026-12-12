
import { Link } from 'react-router-dom'

export default function UnauthorizedPage() {
  return (
    <section style={{ padding: '4rem 2rem', textAlign: 'center' }}>
      <h1>403 - Access Denied</h1>

      <p style={{ margin: '1rem 0', color: '#64748b' }}>
        You don't have permission to access this resource.
      </p>

      <Link to="/">Return Home</Link>
    </section>
  )
}
