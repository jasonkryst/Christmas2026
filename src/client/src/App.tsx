import { lazy, Suspense } from 'react'
import { BrowserRouter, Navigate, Route, Routes } from 'react-router-dom'
import { HallOfFame } from './pages/HallOfFame'
import { Home } from './pages/Home'
import { HostPage } from './pages/HostPage'
import { JoinPage } from './pages/JoinPage'
import { TvPreview } from './pages/TvPreview'

// Admin is only for a few people: keep it out of the phones' download.
const AdminApp = lazy(() => import('./admin/AdminApp'))

export function App() {
  return (
    <BrowserRouter>
      <Routes>
        <Route path="/" element={<Home />} />
        <Route path="/join/:code" element={<JoinPage />} />
        <Route path="/join" element={<Navigate to="/" replace />} />
        <Route path="/host" element={<HostPage />} />
        <Route path="/hall-of-fame" element={<HallOfFame />} />
        <Route path="/tv-preview" element={<TvPreview />} />
        <Route path="/admin/*" element={<Suspense fallback={null}><AdminApp /></Suspense>} />
        <Route path="*" element={<Navigate to="/" replace />} />
      </Routes>
    </BrowserRouter>
  )
}
