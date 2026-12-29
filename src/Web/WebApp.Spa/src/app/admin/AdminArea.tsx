import { Route, Routes } from 'react-router'

import { NotFoundState } from '@/shared/states/NotFoundState'

import { AdminHome } from './AdminHome'

export default function AdminArea() {
  return (
    <Routes>
      <Route index element={<AdminHome />} />
      <Route path="*" element={<NotFoundState />} />
    </Routes>
  )
}
